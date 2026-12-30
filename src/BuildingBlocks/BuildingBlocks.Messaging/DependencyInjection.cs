using BuildingBlocks.Application.IntegrationEvents;
using BuildingBlocks.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuildingBlocks.Messaging
{
    public static class DependencyInjection
    {
        // النشر (Outbox + الإرسال في الخلفية) والاستهلاك (اختياري) لخدمة واحدة
        public static IServiceCollection AddMessaging<TContext>(this IServiceCollection services, IConfiguration configuration,
            Action<EventSubscriptions>? subscribe = null) where TContext : DbContext
        {
            services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
            services.AddSingleton<RabbitMqConnection>();
            services.AddHealthChecks().AddCheck<RabbitMqHealthCheck>("rabbitmq", HealthStatus.Degraded);

            // النشر
            services.AddScoped<IEventPublisher, OutboxEventPublisher<TContext>>();
            services.AddHostedService<OutboxDispatcher<TContext>>();

            // الاستهلاك
            var subscriptions = new EventSubscriptions(services);
            subscribe?.Invoke(subscriptions);
            services.AddSingleton(subscriptions);
            services.AddHostedService<RabbitMqSubscriber<TContext>>();

            return services;
        }
    }
}
