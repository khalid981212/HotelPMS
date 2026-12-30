using BuildingBlocks.Application.IntegrationEvents;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Messaging
{
    // الأحداث التي تستهلكها الخدمة ومعالجاتها - تُسجَّل في Program.cs لكل خدمة
    public sealed class EventSubscriptions
    {
        private readonly IServiceCollection _services;
        internal Dictionary<string, Type> EventTypes { get; } = new();

        public EventSubscriptions(IServiceCollection services)
        {
            _services = services;
        }

        public EventSubscriptions Subscribe<TEvent, THandler>()
            where TEvent : IntegrationEvent
            where THandler : class, IIntegrationEventHandler<TEvent>
        {
            EventTypes[typeof(TEvent).Name] = typeof(TEvent);
            _services.AddScoped<IIntegrationEventHandler<TEvent>, THandler>();
            return this;
        }
    }
}
