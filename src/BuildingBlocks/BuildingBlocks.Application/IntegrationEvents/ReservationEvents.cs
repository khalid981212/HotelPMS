namespace BuildingBlocks.Application.IntegrationEvents
{
    // عقود أحداث خدمة الحجوزات - تستهلكها خدمة الدفع والإشعارات والاستقبال

    public sealed record ReservationCreated : IntegrationEvent
    {
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public string GuestName { get; init; } = string.Empty;
        public string GuestEmail { get; init; } = string.Empty;
        public string? GuestPhone { get; init; }
        public DateOnly CheckIn { get; init; }
        public DateOnly CheckOut { get; init; }
        public decimal Total { get; init; }
        public string CurrencyCode { get; init; } = string.Empty;
        public DateTime ExpiresAt { get; init; }
    }

    public sealed record ReservationConfirmed : IntegrationEvent
    {
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public string GuestName { get; init; } = string.Empty;
        public string GuestEmail { get; init; } = string.Empty;
        public string? GuestPhone { get; init; }
        public DateOnly CheckIn { get; init; }
        public DateOnly CheckOut { get; init; }
        public int Rooms { get; init; }
        public decimal Total { get; init; }
        public string CurrencyCode { get; init; } = string.Empty;

        // 1 الموقع / التطبيق (عمولة المنصة) · 2 الاستقبال (بلا عمولة)
        public int Source { get; init; } = 1;
    }

    public sealed record ReservationCancelled : IntegrationEvent
    {
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public string GuestEmail { get; init; } = string.Empty;
        public string? Reason { get; init; }
        public bool WasConfirmed { get; init; }
        public bool RefundEligible { get; init; }     // ألغاه الضيف ضمن الإلغاء المجاني، فخدمة الدفع تسترجع تلقائياً
    }

    // رسالة في محادثة الحجز، والإشعارات تنبّه الطرف الآخر (بريد الضيف / بريد تنبيهات الفندق)
    public sealed record ReservationMessageSent : IntegrationEvent
    {
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public int Sender { get; init; }               // 1 الضيف · 2 الفندق
        public string SenderName { get; init; } = string.Empty;
        public string GuestName { get; init; } = string.Empty;
        public string GuestEmail { get; init; } = string.Empty;
        public string Preview { get; init; } = string.Empty;   // أول 300 حرف
    }

    // دفعة وصلت لحجز لا يقبلها (انتهت مهلته أو أُلغي أو مدفوع بالكامل)، فتسترجعها خدمة الدفع تلقائياً
    public sealed record ReservationPaymentRejected : IntegrationEvent
    {
        public string PaymentReference { get; init; } = string.Empty;
        public string ReservationNumber { get; init; } = string.Empty;
        public int PropertyId { get; init; }
        public decimal Amount { get; init; }
        public string Reason { get; init; } = string.Empty;
    }
}
