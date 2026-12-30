using System.Text.Json;
using BuildingBlocks.Application.IntegrationEvents;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Infrastructure.Messaging
{
    // ينشر بالكتابة في جدول Outbox لقاعدة بيانات الخدمة نفسها - الإرسال الفعلي في OutboxDispatcher
    public sealed class OutboxEventPublisher<TContext> : IEventPublisher where TContext : DbContext
    {
        public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly TContext _context;

        public OutboxEventPublisher(TContext context)
        {
            _context = context;
        }

        public Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : IntegrationEvent
        {
            _context.Set<OutboxMessage>().Add(new OutboxMessage
            {
                Id = @event.EventId,
                Type = typeof(TEvent).Name,
                Payload = JsonSerializer.Serialize(@event, JsonOptions),
                OccurredAt = @event.OccurredAt
            });

            return Task.CompletedTask;
        }
    }
}
