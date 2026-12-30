namespace BuildingBlocks.Application.IntegrationEvents
{
    // حدث بين الخدمات (عبر RabbitMQ) - غير الـ Command/Query الداخلية
    // يُكتب في جدول Outbox داخل نفس Transaction العملية، ثم يُرسل في الخلفية:
    // لا حدث بلا عملية ناجحة، ولا عملية ناجحة يضيع حدثها لو توقف RabbitMQ
    public abstract record IntegrationEvent
    {
        public Guid EventId { get; init; } = Guid.NewGuid();
        public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    }

    // الكتابة في Outbox فقط - يُحفظ مع SaveChanges القادم للعملية نفسها
    public interface IEventPublisher
    {
        Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : IntegrationEvent;
    }

    // معالج حدث قادم من خدمة أخرى - يجب أن يكون آمناً للتكرار (قد يصل الحدث أكثر من مرة)
    public interface IIntegrationEventHandler<in TEvent> where TEvent : IntegrationEvent
    {
        Task HandleAsync(TEvent @event, CancellationToken cancellationToken);
    }
}
