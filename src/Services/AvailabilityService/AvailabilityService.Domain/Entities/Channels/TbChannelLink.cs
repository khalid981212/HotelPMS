using AvailabilityService.Domain.Constants;
using BuildingBlocks.Domain.Common;

namespace AvailabilityService.Domain.Entities.Channels
{
    // ربط نوع غرفة بقناة أخرى (Airbnb · Booking.com · Vrbo ...) عبر iCal:
    //  - التصدير: القناة تقرأ رابطنا (ExportToken) فتُقفل الليالي المباعة عندنا
    //  - الاستيراد: نقرأ رابط القناة (ImportUrl) كل 15 دقيقة، وحجوزاتها تُنقص إتاحتنا (External)
    public class TbChannelLink : BaseEntity
    {
        public int PropertyId { get; set; }
        public int RoomTypeId { get; set; }
        public int Channel { get; set; } = ChannelType.Other;
        public string Name { get; set; } = null!;             // «Airbnb - الجناح البحري»
        public string? ImportUrl { get; set; }                // رابط تقويم القناة (اختياري: تصدير فقط)
        public string ExportToken { get; set; } = null!;      // سرّ رابط تقويمنا (يُجدَّد عند التسريب)
        public bool IsActive { get; set; } = true;

        public DateTime? LastSyncAt { get; set; }
        public int LastSyncStatus { get; set; } = ChannelSyncStatus.Never;
        public string? LastError { get; set; }
        public int LastBlocks { get; set; }                   // حجوزات القناة في آخر تزامن
        public int OverbookedNights { get; set; }             // ليالٍ تجاوزت السعة بعد التزامن (حجز مزدوج)
        public DateTime? LastExportAt { get; set; }           // آخر قراءة لرابطنا من القناة

        public ICollection<TbChannelBlock> Blocks { get; set; } = new List<TbChannelBlock>();
    }

    // حجز من القناة (VEVENT): ليلة الخروج لا تُحسب
    public class TbChannelBlock : BaseEntity
    {
        public int LinkId { get; set; }
        public TbChannelLink Link { get; set; } = null!;
        public string Uid { get; set; } = null!;
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string? Summary { get; set; }
    }
}
