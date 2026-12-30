namespace BuildingBlocks.Application.IntegrationEvents
{
    // عقود أحداث خدمة الفنادق - مشتركة بين الناشر والمستهلكين (لا تُغيَّر أسماؤها بعد النشر)

    // الحالة الكاملة لنوع غرفة بعد أي تغيير (إضافة غرف، تعطيل، إخفاء، حذف)
    // يحمل الحالة لا الفرق: وصوله مكرراً أو متأخراً لا يفسد البيانات (الأقدم يُتجاهل بـ OccurredAt)
    public sealed record RoomTypeInventoryChanged : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public int RoomTypeId { get; init; }
        public string RoomTypeName { get; init; } = string.Empty;
        public int MaxAdults { get; init; }
        public int MaxChildren { get; init; }
        public int TotalRooms { get; init; }          // كل الغرف غير المحذوفة
        public int SellableRooms { get; init; }       // الصالحة للبيع فقط
        public bool IsBookable { get; init; }         // النوع مفعّل والفندق مفعّل وغير محذوفين
        public bool IsDeleted { get; init; }          // حُذف النوع نفسه (غير القابل للحجز قد يكون لفندق ما زال مسودة)
    }

    // فندق مسجَّل ذاتياً أُرسل للمراجعة: بريد لمدير المنصة
    public sealed record PropertyListingSubmitted : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public string PropertyName { get; init; } = string.Empty;
        public string? City { get; init; }
        public string? Country { get; init; }
        public string? Email { get; init; }
        public string? Phone { get; init; }
    }

    // قرار المنصة في طلب الانضمام: بريد للفندق (موافقة أو رفض بالسبب)
    public sealed record PropertyListingReviewed : IntegrationEvent
    {
        public int PropertyId { get; init; }
        public string PropertyName { get; init; } = string.Empty;
        public bool Approved { get; init; }
        public string? Note { get; init; }
    }
}
