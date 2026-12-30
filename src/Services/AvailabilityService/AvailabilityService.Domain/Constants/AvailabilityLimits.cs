namespace AvailabilityService.Domain.Constants
{
    public static class AvailabilityLimits
    {
        public const int MaxNights = 30;            // أقصى مدة حجز واحد
        public const int MaxRoomsPerHold = 10;
        public const int HoldMinutes = 15;          // مدة الحجز المؤقت قبل انتهائه
        public const int MaxCalendarDays = 93;      // أقصى نطاق لتقويم الداشبورد (3 أشهر)
        public const int MaxAdvanceDays = 730;      // أبعد تاريخ يُقبل (سنتان)
    }
}
