namespace BuildingBlocks.Application.IntegrationEvents
{
    // عقود أحداث خدمة الاستقبال - تستهلكها الحجوزات (الحالة) والتدبير المنزلي والإشعارات

    public sealed record StayRoomInfo
    {
        public int RoomId { get; init; }
        public string RoomNumber { get; init; } = string.Empty;
        public int RoomTypeId { get; init; }
    }

    public sealed record GuestCheckedIn : IntegrationEvent
    {
        public int StayId { get; init; }
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public string GuestName { get; init; } = string.Empty;
        public DateOnly DepartureDate { get; init; }
        public DateTime CheckedInAt { get; init; }
        public List<StayRoomInfo> Rooms { get; init; } = new();
    }

    // الغرف المحررة: يضعها التدبير المنزلي «تحتاج تنظيف»
    public sealed record GuestCheckedOut : IntegrationEvent
    {
        public int StayId { get; init; }
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public DateTime CheckedOutAt { get; init; }
        public bool EarlyDeparture { get; init; }
        public List<StayRoomInfo> Rooms { get; init; } = new();
    }

    public sealed record GuestRoomMoved : IntegrationEvent
    {
        public int StayId { get; init; }
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public StayRoomInfo FromRoom { get; init; } = new();
        public StayRoomInfo ToRoom { get; init; } = new();
        public string? Reason { get; init; }
    }
}
