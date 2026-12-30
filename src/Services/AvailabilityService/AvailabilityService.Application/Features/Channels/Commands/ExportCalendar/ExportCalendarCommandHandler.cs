using AvailabilityService.Application.Common;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Channels;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace AvailabilityService.Application.Features.Channels.Commands.ExportCalendar
{
    // ليلة غير متاحة للقناة = إيقاف بيع، أو نوع غير قابل للحجز، أو لم يبقَ غرفة بعد:
    //   حجوزاتنا (مؤكدة + مؤقتة) + حجوزات القنوات الأخرى - حجوزات هذه القناة نفسها لا تُعاد إليها
    public class ExportCalendarCommandHandler : ICommandHandler<ExportCalendarCommand, string?>
    {
        private readonly IUnitOfWork _unitOfWork;

        public ExportCalendarCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<string?> Handle(ExportCalendarCommand request, CancellationToken cancellationToken)
        {
            var link = await _unitOfWork.Repository<TbChannelLink>().FirstOrDefaultAsync(l => l.ExportToken == request.Token, cancellationToken: cancellationToken);
            if (link == null || !link.IsActive) return null;

            var from = ChannelSynchronizer.Today;
            var to = from.AddDays(ChannelLimits.HorizonDays);

            var type = await _unitOfWork.Repository<TbRoomTypeInventory>().Query(asNoTracking: true)
                .FirstOrDefaultAsync(t => t.RoomTypeId == link.RoomTypeId, cancellationToken);

            var nights = new List<DateOnly>();
            if (type == null || !type.IsBookable || type.SellableRooms <= 0)
            {
                for (var d = from; d < to; d = d.AddDays(1)) nights.Add(d);
            }
            else
            {
                var days = await _unitOfWork.Repository<TbInventoryDay>().Query(asNoTracking: true)
                    .Where(d => d.RoomTypeId == link.RoomTypeId && d.Date >= from && d.Date < to)
                    .Select(d => new { d.Date, d.Booked, d.Held, d.External, d.StopSell })
                    .ToListAsync(cancellationToken);

                // حجوزات هذه القناة لكل ليلة (تُطرح من External)
                var own = await _unitOfWork.Repository<TbChannelBlock>().Query(asNoTracking: true)
                    .Where(b => b.LinkId == link.Id && b.EndDate > from && b.StartDate < to)
                    .Select(b => new { b.StartDate, b.EndDate })
                    .ToListAsync(cancellationToken);
                int OwnOn(DateOnly date) => own.Count(b => b.StartDate <= date && b.EndDate > date);

                nights.AddRange(days
                    .Where(d => d.StopSell || d.Booked + d.Held + Math.Max(0, d.External - OwnOn(d.Date)) >= type.SellableRooms)
                    .Select(d => d.Date));
            }

            link.LastExportAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();

            return ICalendar.Build(type?.RoomTypeName ?? link.Name, $"nz{link.Id}", ICalendar.Ranges(nights));
        }
    }
}
