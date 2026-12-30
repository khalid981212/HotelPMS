using AvailabilityService.Domain.Constants;
using BuildingBlocks.Domain.Common;

namespace AvailabilityService.Domain.Entities.Holds
{
    // حجز مؤقت للغرف أثناء إتمام الحجز والدفع - ينتهي تلقائياً إن لم يُؤكَّد
    public class TbHold : BaseEntity
    {
        public string Code { get; set; } = null!;           // يُعطى لخدمة الحجوزات (فريد)
        public int PropertyId { get; set; }
        public int RoomTypeId { get; set; }
        public DateOnly CheckIn { get; set; }
        public DateOnly CheckOut { get; set; }               // ليلة الخروج لا تُحسب
        public int Rooms { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int Status { get; set; } = HoldStatus.Active;
        public string? Reference { get; set; }              // رقم الحجز في خدمة الحجوزات
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? ReleasedAt { get; set; }

        public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;
    }
}
