using AvailabilityService.Domain.Constants;

namespace AvailabilityService.Application.Common
{
    // عزل الفنادق: null = مدير المنصة، رقم = فندق المستخدم فقط
    public static class AvailabilityAccess
    {
        public const string Denied = "لا تملك صلاحية على هذا الفندق";

        public static bool CanAccess(int? scope, int propertyId) => scope == null || scope == propertyId;

        // اليوم بتوقيت متساهل (أمس UTC) حتى لا يُرفض حجز الليلة الحالية في المناطق المتقدمة زمنياً
        public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        // تحقق نطاق الإقامة: null = صحيح، وإلا رسالة الخطأ
        public static string? ValidateStay(DateOnly checkIn, DateOnly checkOut)
        {
            var nights = checkOut.DayNumber - checkIn.DayNumber;
            if (nights < 1) return "تاريخ الخروج يجب أن يكون بعد تاريخ الدخول";
            if (nights > AvailabilityLimits.MaxNights) return $"أقصى مدة للحجز {AvailabilityLimits.MaxNights} ليلة";
            if (checkIn < Today) return "تاريخ الدخول في الماضي";
            if (checkIn.DayNumber - Today.DayNumber > AvailabilityLimits.MaxAdvanceDays) return "تاريخ الدخول بعيد جداً";
            return null;
        }
    }
}

namespace AvailabilityService.Application.Common
{
    public static class AvailabilityCache
    {
        public const string Prefix = "avail:";
    }
}
