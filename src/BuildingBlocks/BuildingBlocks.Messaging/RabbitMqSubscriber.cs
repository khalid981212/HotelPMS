using System.Globalization;
using System.Text;
using System.Text.Json;
using BuildingBlocks.Application.IntegrationEvents;
using BuildingBlocks.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace BuildingBlocks.Messaging
{
    // يستهلك أحداث الخدمات الأخرى: طابور دائم لكل حدث (service.EventName) مربوط بالـ Exchange
    // Inbox: الحدث المعالَج مسبقاً يُتجاهل.
    // عند الفشل ينتظر الحدث في <queue>.retry ثم يعود للمعالجة، وبعد MaxDeliveryAttempts ينتقل إلى <queue>.failed
    // ما في failed لا يُحذف تلقائياً: يُعالج السبب ثم تُنقل الرسائل إلى الطابور الأصلي من لوحة RabbitMQ
    public sealed class RabbitMqSubscriber<TContext> : BackgroundService where TContext : DbContext
    {
        private const string AttemptHeader = "x-attempt";
        private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(10);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly RabbitMqConnection _rabbit;
        private readonly EventSubscriptions _subscriptions;
        private readonly ILogger<RabbitMqSubscriber<TContext>> _logger;
        private IChannel? _channel;

        public RabbitMqSubscriber(IServiceScopeFactory scopeFactory, RabbitMqConnection rabbit, EventSubscriptions subscriptions,
            ILogger<RabbitMqSubscriber<TContext>> logger)
        {
            _scopeFactory = scopeFactory;
            _rabbit = rabbit;
            _subscriptions = subscriptions;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_subscriptions.EventTypes.Count == 0)
                return;

            // إعادة المحاولة حتى يتوفر RabbitMQ، ثم إعادة الاشتراك إن انقطعت القناة
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (_channel is not { IsOpen: true })
                        await SubscribeAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("تعذّر الاشتراك في RabbitMQ ({Message}) - إعادة المحاولة بعد {Seconds} ثوانٍ", ex.Message, ReconnectDelay.TotalSeconds);
                }

                await Task.Delay(ReconnectDelay, stoppingToken);
            }
        }

        private async Task SubscribeAsync(CancellationToken cancellationToken)
        {
            var options = _rabbit.Options;
            var service = string.IsNullOrWhiteSpace(options.ServiceName) ? "service" : options.ServiceName;

            var channel = await _rabbit.CreateChannelAsync(cancellationToken);
            await _rabbit.DeclareExchangeAsync(channel, cancellationToken);
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: cancellationToken);

            foreach (var (eventName, eventType) in _subscriptions.EventTypes)
            {
                var queue = $"{service}.{eventName}";
                await channel.QueueDeclareAsync(queue: queue, durable: true, exclusive: false, autoDelete: false, arguments: null,
                    cancellationToken: cancellationToken);
                await channel.QueueDeclareAsync(queue: FailedQueue(queue), durable: true, exclusive: false, autoDelete: false, arguments: null,
                    cancellationToken: cancellationToken);
                // رسالة الانتظار تنتهي مدتها فتعود إلى الطابور الأصلي (عبر الـ Exchange الافتراضي)
                await channel.QueueDeclareAsync(queue: RetryQueue(queue), durable: true, exclusive: false, autoDelete: false,
                    arguments: new Dictionary<string, object?>
                    {
                        ["x-dead-letter-exchange"] = string.Empty,
                        ["x-dead-letter-routing-key"] = queue
                    },
                    cancellationToken: cancellationToken);
                await channel.QueueBindAsync(queue: queue, exchange: options.Exchange, routingKey: eventName, arguments: null,
                    cancellationToken: cancellationToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, delivery) => await OnMessageAsync(channel, queue, eventType, delivery, cancellationToken);

                await channel.BasicConsumeAsync(queue: queue, autoAck: false, consumer: consumer, cancellationToken: cancellationToken);
                _logger.LogInformation("مشترك في {Queue}", queue);
            }

            _channel = channel;
        }

        private async Task OnMessageAsync(IChannel channel, string queue, Type eventType, BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
        {
            IntegrationEvent? @event = null;
            try
            {
                var json = Encoding.UTF8.GetString(delivery.Body.Span);
                @event = (IntegrationEvent?)JsonSerializer.Deserialize(json, eventType, OutboxEventPublisher<TContext>.JsonOptions);
                if (@event == null)
                {
                    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<TContext>();
                var inbox = context.Set<InboxMessage>();

                if (await inbox.AnyAsync(x => x.Id == @event.EventId && x.Consumer == queue, cancellationToken))
                {
                    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
                    return;
                }

                // IIntegrationEventHandler<TEvent> للنوع الفعلي للحدث
                var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(eventType);
                var handler = scope.ServiceProvider.GetRequiredService(handlerType);
                var handle = handlerType.GetMethod(nameof(IIntegrationEventHandler<IntegrationEvent>.HandleAsync))!;
                await (Task)handle.Invoke(handler, new object[] { @event, cancellationToken })!;

                inbox.Add(new InboxMessage { Id = @event.EventId, Consumer = queue, Type = eventType.Name, ProcessedAt = DateTime.UtcNow });
                await context.SaveChangesAsync(cancellationToken);

                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // الخدمة تتوقف: الرسالة بلا تأكيد فتعود للطابور عند إغلاق القناة
            }
            catch (Exception ex)
            {
                await HandleFailureAsync(channel, queue, delivery, ex, isMalformed: @event == null && ex is JsonException, cancellationToken);
            }
        }

        private async Task HandleFailureAsync(IChannel channel, string queue, BasicDeliverEventArgs delivery, Exception error, bool isMalformed,
            CancellationToken cancellationToken)
        {
            var options = _rabbit.Options;
            var attempt = AttemptOf(delivery) + 1;
            // JSON تالف لا تصلحه الإعادة
            var isFinal = isMalformed || attempt >= options.MaxDeliveryAttempts;
            var target = isFinal ? FailedQueue(queue) : RetryQueue(queue);

            var properties = new BasicProperties(delivery.BasicProperties)
            {
                DeliveryMode = DeliveryModes.Persistent,
                Expiration = isFinal ? null : (Math.Max(1, options.RetryDelaySeconds) * 1000).ToString(CultureInfo.InvariantCulture),
                Headers = new Dictionary<string, object?> { [AttemptHeader] = attempt }
            };
            if (isFinal)
            {
                var reason = error.GetBaseException().Message;
                properties.Headers["x-error"] = reason.Length > 500 ? reason[..500] : reason;
            }

            try
            {
                // النسخة الجديدة تُؤكَّد قبل حذف الأصل: قد يتكرر الحدث (يمنعه Inbox) لكنه لا يضيع
                await channel.BasicPublishAsync(exchange: string.Empty, routingKey: target, mandatory: true, basicProperties: properties,
                    body: delivery.Body, cancellationToken: cancellationToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "تعذّر نقل حدث فاشل إلى {Target} - يبقى في {Queue}", target, queue);
                if (channel.IsOpen)
                    await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken: CancellationToken.None);
                return;
            }

            if (isFinal)
                _logger.LogError(error, "فشلت معالجة حدث من {Queue} نهائياً في المحاولة {Attempt} - نُقل إلى {Target}", queue, attempt, target);
            else
                _logger.LogWarning(error, "فشلت معالجة حدث من {Queue} في المحاولة {Attempt} من {Max} - يُعاد بعد {Seconds} ثانية",
                    queue, attempt, options.MaxDeliveryAttempts, options.RetryDelaySeconds);
        }

        private static string RetryQueue(string queue) => $"{queue}.retry";
        private static string FailedQueue(string queue) => $"{queue}.failed";

        private static int AttemptOf(BasicDeliverEventArgs delivery)
            => delivery.BasicProperties.Headers?.TryGetValue(AttemptHeader, out var value) == true && value is int attempt ? attempt : 0;

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            await base.StopAsync(cancellationToken);

            if (_channel != null)
            {
                try { await _channel.DisposeAsync(); }
                catch { /* القناة مغلقة أصلاً */ }
            }
        }
    }
}
