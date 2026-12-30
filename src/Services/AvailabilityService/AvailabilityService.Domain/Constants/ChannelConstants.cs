namespace AvailabilityService.Domain.Constants
{
    // القنوات الأخرى التي يبيع عليها الفندق نفس الغرف (ربط iCal)
    public static class ChannelType
    {
        public const int Airbnb = 1;
        public const int Booking = 2;
        public const int Vrbo = 3;
        public const int Google = 4;
        public const int Expedia = 5;
        public const int Other = 9;

        public static readonly IReadOnlyDictionary<int, string> Names = new Dictionary<int, string>
        {
            { Airbnb, "Airbnb" },
            { Booking, "Booking.com" },
            { Vrbo, "Vrbo" },
            { Google, "Google" },
            { Expedia, "Expedia" },
            { Other, "قناة أخرى" }
        };

        public static string GetName(int type) => Names.TryGetValue(type, out var name) ? name : "قناة أخرى";
    }

    public static class ChannelSyncStatus
    {
        public const int Never = 0;
        public const int Ok = 1;
        public const int Failed = 2;
    }

    public static class ChannelLimits
    {
        // نطاق التصدير والاستيراد من اليوم
        public const int HorizonDays = 365;

        public static readonly TimeSpan SyncInterval = TimeSpan.FromMinutes(15);

        public const int MaxLinksPerRoomType = 10;
        public const int MaxCalendarBytes = 2 * 1024 * 1024;
    }
}
