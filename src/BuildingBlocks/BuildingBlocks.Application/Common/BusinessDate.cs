namespace BuildingBlocks.Application.Common
{
    // «اليوم» التشغيلي للفندق بتوقيته (الوصول والمغادرة والترتيب اليومي) - لا بتوقيت UTC
    // بعد منتصف الليل في الرياض يظل UTC في «أمس» ثلاث ساعات، وفي دبي أربعاً
    public static class BusinessDate
    {
        // الأسواق الحالية (الخليج وتركيا) بين +3 و +4، ونستخدم +3 احتياطاً حين لا تُعرف المنطقة
        private static readonly TimeSpan FallbackOffset = TimeSpan.FromHours(3);

        public static DateOnly Today(string? timeZoneId) => DateOnly.FromDateTime(Now(timeZoneId));

        public static DateTime Now(string? timeZoneId)
        {
            var utc = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId.Trim(), out var zone))
                return TimeZoneInfo.ConvertTimeFromUtc(utc, zone);
            return utc + FallbackOffset;
        }

        // لحظة UTC بتوقيت الفندق (لحساب يوم الدخول والخروج الفعلي)
        public static DateTime ToLocal(DateTime utc, string? timeZoneId)
        {
            utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            if (!string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId.Trim(), out var zone))
                return TimeZoneInfo.ConvertTimeFromUtc(utc, zone);
            return utc + FallbackOffset;
        }

        // بداية اليوم المحلي بـ UTC (نهاية اليوم = بداية التالي)
        public static DateTime StartUtc(DateOnly date, string? timeZoneId)
        {
            var local = date.ToDateTime(TimeOnly.MinValue);
            if (!string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId.Trim(), out var zone))
                return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), zone);
            return DateTime.SpecifyKind(local - FallbackOffset, DateTimeKind.Utc);
        }
    }
}
