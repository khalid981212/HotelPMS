using AvailabilityService.Application.Common.External;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Channels;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AvailabilityService.Application.Common
{
    // تزامن رابط قناة: نقرأ تقويمها ونحفظ حجوزاتها في TbChannelBlocks، ومنها يُحسب External لكل ليلة
    // الحجوزات تُستبدل كاملة بكل تزامن (الملغى في القناة يختفي) · الماضي لا يُستورد
    public class ChannelSynchronizer
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InventoryDays _days;
        private readonly IChannelCalendarFetcher _fetcher;
        private readonly ILogger<ChannelSynchronizer> _logger;

        public ChannelSynchronizer(IUnitOfWork unitOfWork, InventoryDays days, IChannelCalendarFetcher fetcher, ILogger<ChannelSynchronizer> logger)
        {
            _unitOfWork = unitOfWork;
            _days = days;
            _fetcher = fetcher;
            _logger = logger;
        }

        public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        // (نجح؟، رسالة)
        public async Task<(bool Ok, string Message)> SyncAsync(TbChannelLink link, CancellationToken cancellationToken)
        {
            var from = Today;
            var to = from.AddDays(ChannelLimits.HorizonDays);
            link.LastSyncAt = DateTime.UtcNow;

            if (string.IsNullOrWhiteSpace(link.ImportUrl))
            {
                link.LastSyncStatus = ChannelSyncStatus.Ok;
                link.LastError = null;
                await _unitOfWork.SaveChangesAsync();
                return (true, "رابط تصدير فقط - لا تقويم للاستيراد");
            }

            var (content, error) = await _fetcher.FetchAsync(link.ImportUrl, cancellationToken);
            if (content == null || !content.Contains("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase))
            {
                link.LastSyncStatus = ChannelSyncStatus.Failed;
                link.LastError = error ?? "الرابط لا يعيد تقويم iCal صالحاً";
                await _unitOfWork.SaveChangesAsync();
                _logger.LogWarning("تزامن القناة {LinkId} فشل: {Error}", link.Id, link.LastError);
                return (false, link.LastError);
            }

            // حجوزات القناة في النطاق (ما يمتد من الماضي يُقصّ إلى اليوم)
            var events = ICalendar.Parse(content)
                .Where(e => e.End > from && e.Start < to)
                .Select(e => e with { Start = e.Start < from ? from : e.Start, End = e.End > to ? to : e.End })
                .ToList();

            var blocks = _unitOfWork.Repository<TbChannelBlock>();
            await blocks.HardDeleteWhereAsync(b => b.LinkId == link.Id, cancellationToken);
            foreach (var e in events)
                await blocks.AddAsync(new TbChannelBlock { LinkId = link.Id, Uid = e.Uid, StartDate = e.Start, EndDate = e.End, Summary = e.Summary }, null, cancellationToken);
            await _unitOfWork.SaveChangesAsync();

            // سطور الليالي المحجوزة في القناة ثم إعادة حساب External للنطاق كله
            foreach (var night in events.SelectMany(e => Nights(e.Start, e.End)).Distinct())
                await _days.EnsureAsync(link.PropertyId, link.RoomTypeId, night, night.AddDays(1));
            await _days.RecomputeExternalAsync(link.RoomTypeId, from, to);

            link.OverbookedNights = await OverbookedAsync(link.RoomTypeId, from, to, cancellationToken);
            link.LastBlocks = events.Count;
            link.LastSyncStatus = ChannelSyncStatus.Ok;
            link.LastError = null;
            await _unitOfWork.SaveChangesAsync();

            if (link.OverbookedNights > 0)
                _logger.LogWarning("حجز مزدوج: {Nights} ليلة لنوع الغرفة {RoomTypeId} تجاوزت السعة بعد تزامن {LinkId}", link.OverbookedNights, link.RoomTypeId, link.Id);

            return (true, $"{events.Count} حجز من {ChannelType.GetName(link.Channel)}" + (link.OverbookedNights > 0 ? $" · تنبيه: {link.OverbookedNights} ليلة محجوزة أكثر من السعة" : ""));
        }

        // بعد حذف رابط أو إيقافه: حجوزاته لا تُحسب
        public Task RecomputeAsync(int roomTypeId) => _days.RecomputeExternalAsync(roomTypeId, Today, Today.AddDays(ChannelLimits.HorizonDays));

        private async Task<int> OverbookedAsync(int roomTypeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            var sellable = await _unitOfWork.Repository<TbRoomTypeInventory>().Query(asNoTracking: true)
                .Where(t => t.RoomTypeId == roomTypeId).Select(t => t.SellableRooms).FirstOrDefaultAsync(cancellationToken);
            return await _unitOfWork.Repository<TbInventoryDay>().Query(asNoTracking: true)
                .CountAsync(d => d.RoomTypeId == roomTypeId && d.Date >= from && d.Date < to && d.External > 0
                    && d.Booked + d.Held + d.External > sellable, cancellationToken);
        }

        private static IEnumerable<DateOnly> Nights(DateOnly start, DateOnly end)
        {
            for (var d = start; d < end; d = d.AddDays(1)) yield return d;
        }
    }
}
