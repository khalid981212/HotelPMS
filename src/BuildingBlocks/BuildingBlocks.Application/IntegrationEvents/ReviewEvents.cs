namespace BuildingBlocks.Application.IntegrationEvents
{
    // عقود أحداث خدمة التقييمات - تستهلكها الإشعارات (البريد) والفنادق (المتوسط في البحث)

    // بعد الخروج: بريد للضيف برابط التقييم (صالح مرة واحدة)
    public sealed record ReviewInvitationCreated : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public string ReservationNumber { get; init; } = string.Empty;
        public string GuestName { get; init; } = string.Empty;
        public string GuestEmail { get; init; } = string.Empty;
        public string Token { get; init; } = string.Empty;
        public DateTime ExpiresAt { get; init; }
    }

    // تقييم جديد: بريد للفندق
    public sealed record ReviewSubmitted : IntegrationEvent
    {
        public int ReviewId { get; init; }
        public int PropertyId { get; init; }
        public string ReservationNumber { get; init; } = string.Empty;
        public string GuestName { get; init; } = string.Empty;
        public decimal Score { get; init; }
        public string? Title { get; init; }
        public string? Positive { get; init; }
        public string? Negative { get; init; }
    }

    // تغيّر متوسط المنشأة (تقييم جديد أو إخفاء أو إظهار)، وخدمة الفنادق تعرضه وترتّب به
    public sealed record PropertyRatingChanged : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public int Count { get; init; }
        public decimal Score { get; init; }
    }
}
