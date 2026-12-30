namespace BuildingBlocks.Application.IntegrationEvents
{
    // عقود أحداث خدمة التدبير المنزلي - يستهلكها الاستقبال (لوحة الغرف) والإشعارات لاحقاً
    public sealed record RoomHousekeepingStatusChanged : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public int RoomId { get; init; }
        public string RoomNumber { get; init; } = string.Empty;
        public int Status { get; init; }              // 1 نظيفة · 2 تحتاج تنظيف · 3 مفحوصة
        public string StatusName { get; init; } = string.Empty;
        public bool IsReadyForGuest { get; init; }    // نظيفة أو مفحوصة
    }

    // بلاغ عطل أثناء التنظيف: للصيانة ومدير الفندق
    public sealed record RoomIssueReported : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public int RoomId { get; init; }
        public string RoomNumber { get; init; } = string.Empty;
        public string Issue { get; init; } = string.Empty;
        public string? ReportedBy { get; init; }
    }
}
