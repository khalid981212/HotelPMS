namespace BuildingBlocks.Infrastructure.Messaging
{
    // حدث بانتظار الإرسال إلى RabbitMQ - يُكتب مع العملية نفسها في Transaction واحدة
    public class OutboxMessage
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = null!;          // اسم الحدث = مفتاح التوجيه في RabbitMQ
        public string Payload { get; set; } = null!;       // JSON
        public DateTime OccurredAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public int Attempts { get; set; }
        public string? Error { get; set; }
    }

    // حدث استُهلك مسبقاً - يمنع معالجة نفس الحدث مرتين لنفس المستهلك
    public class InboxMessage
    {
        public Guid Id { get; set; }                       // EventId
        public string Consumer { get; set; } = null!;      // اسم الطابور
        public string Type { get; set; } = null!;
        public DateTime ProcessedAt { get; set; }
    }
}
