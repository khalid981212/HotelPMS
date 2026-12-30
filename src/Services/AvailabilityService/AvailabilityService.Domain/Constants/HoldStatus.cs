namespace AvailabilityService.Domain.Constants
{
    public static class HoldStatus
    {
        public const int Active = 1;       // يحجز الغرف مؤقتاً (Held)
        public const int Confirmed = 2;    // تحوّل لحجز مؤكد (Booked)
        public const int Released = 3;     // أُلغي قبل التأكيد
        public const int Expired = 4;      // انتهت مدته بلا تأكيد
        public const int Cancelled = 5;    // أُلغي بعد التأكيد (أُعيدت الغرف)

        public static readonly IReadOnlyDictionary<int, string> Names = new Dictionary<int, string>
        {
            { Active, "مؤقت" },
            { Confirmed, "مؤكد" },
            { Released, "مُلغى قبل التأكيد" },
            { Expired, "منتهي" },
            { Cancelled, "مُلغى" }
        };

        public static string GetName(int status) => Names.TryGetValue(status, out var name) ? name : "غير معروف";
    }
}
