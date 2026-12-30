namespace BuildingBlocks.Application.IntegrationEvents
{
    // عقود أحداث خدمة الفوترة - تستهلكها خدمة الإشعارات

    // فاتورة شهرية صدرت لمنشأة: بريد لها بالمبلغ وموعد السداد
    public sealed record InvoiceIssued : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public string InvoiceNumber { get; init; } = string.Empty;
        public int Year { get; init; }
        public int Month { get; init; }
        public int BookingsCount { get; init; }
        public decimal SubscriptionFee { get; init; }
        public decimal CommissionAmount { get; init; }
        public decimal Total { get; init; }
        public string CurrencyCode { get; init; } = string.Empty;
        public DateOnly DueDate { get; init; }
    }

    // حوّلت المنصة صافي رصيد الفندق (التحصيل عبر المنصة): بريد للمنشأة بالتفاصيل
    public sealed record PayoutPaid : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public string PayoutNumber { get; init; } = string.Empty;
        public int BookingsCount { get; init; }
        public decimal GrossAmount { get; init; }
        public decimal CommissionAmount { get; init; }
        public decimal NetAmount { get; init; }
        public string CurrencyCode { get; init; } = string.Empty;
        public string? BankReference { get; init; }
        public string? IbanLast4 { get; init; }
    }
}
