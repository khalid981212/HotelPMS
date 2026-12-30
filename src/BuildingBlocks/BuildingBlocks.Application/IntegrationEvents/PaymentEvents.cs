namespace BuildingBlocks.Application.IntegrationEvents
{
    // عقود أحداث خدمة الدفع - تستهلكها خدمة الحجوزات (التأكيد) والإشعارات لاحقاً

    // دفعة نجحت وتم التحقق منها من البوابة نفسها (لا من رابط العودة)
    public sealed record PaymentSucceeded : IntegrationEvent
    {
        public string PaymentReference { get; init; } = string.Empty;
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public decimal Amount { get; init; }
        public string CurrencyCode { get; init; } = string.Empty;
        public int Provider { get; init; }
        public bool IsTestMode { get; init; }
        public bool CollectedByPlatform { get; init; }   // بوابة المنصة: رصيد للفندق يُحوَّل بعد الخروج (خدمة الفوترة)
    }

    // استرجاع قُبل لدى البوابة (قد يصل لحساب الضيف بعد أيام حسب البنك)
    public sealed record PaymentRefunded : IntegrationEvent
    {
        public string PaymentReference { get; init; } = string.Empty;
        public string RefundReference { get; init; } = string.Empty;
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public decimal Amount { get; init; }
        public string CurrencyCode { get; init; } = string.Empty;
        public string? Reason { get; init; }
        public bool RejectedByReservation { get; init; } // استرجاع دفعة رفضها الحجز أصلاً (لم تُضف لمدفوعاته)
        public bool CollectedByPlatform { get; init; }   // يُخصم من رصيد الفندق لدى المنصة
    }
}
