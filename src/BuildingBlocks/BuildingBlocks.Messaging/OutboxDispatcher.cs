using System.Text;
using BuildingBlocks.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace BuildingBlocks.Messaging
{
    // يرسل أحداث Outbox إلى RabbitMQ في الخلفية كل ثانيتين
    // الناجح يأخذ ProcessedAt، والفاشل يزيد Attempts ويُعاد لاحقاً حتى MaxAttempts
    public sealed class OutboxDispatcher<TContext> : BackgroundService where TContext : DbContext
    {
        private const int MaxAttempts = 20;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly RabbitMqConnection _rabbit;
        private readonly ILogger<OutboxDispatcher<TContext>> _logger;
        private IChannel? _channel;
        private DateTime _lastWarning = DateTime.MinValue;

        public OutboxDispatcher(IServiceScopeFactory scopeFactory, RabbitMqConnection rabbit, ILogger<OutboxDispatcher<TContext>> logger)
        {
            _scopeFactory = scopeFactory;
            _rabbit = rabbit;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var interval = TimeSpan.FromSeconds(Math.Max(1, _rabbit.Options.OutboxIntervalSeconds));

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await DispatchBatchAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // RabbitMQ متوقف: تحذير واحد كل دقيقة بدل إغراق السجل
                    if (DateTime.UtcNow - _lastWarning > TimeSpan.FromMinutes(1))
                    {
                        _logger.LogWarning(ex, "تعذّر إرسال أحداث Outbox - ستُعاد المحاولة تلقائياً");
                        _lastWarning = DateTime.UtcNow;
                    }

                    await ResetChannelAsync();
                }

                await Task.Delay(interval, stoppingToken);
            }
        }

        private async Task DispatchBatchAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<TContext>();

            var messages = await context.Set<OutboxMessage>()
                .Where(m => m.ProcessedAt == null && m.Attempts < MaxAttempts)
                .OrderBy(m => m.OccurredAt)
                .Take(Math.Max(1, _rabbit.Options.OutboxBatchSize))
                .ToListAsync(cancellationToken);

            if (messages.Count == 0)
                return;

            var channel = await GetChannelAsync(cancellationToken);

            foreach (var message in messages)
            {
                try
                {
                    var properties = new BasicProperties
                    {
                        MessageId = message.Id.ToString(),
                        Type = message.Type,
                        ContentType = "application/json",
                        DeliveryMode = DeliveryModes.Persistent
                    };

                    await channel.BasicPublishAsync(exchange: _rabbit.Options.Exchange, routingKey: message.Type, mandatory: false,
                        basicProperties: properties, body: Encoding.UTF8.GetBytes(message.Payload), cancellationToken: cancellationToken);

                    message.ProcessedAt = DateTime.UtcNow;
                    message.Error = null;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // انقطاع الاتصال لا يُحسب على الحدث: يبقى في الانتظار حتى يعود RabbitMQ
                    if (channel.IsOpen)
                    {
                        message.Attempts++;
                        if (message.Attempts >= MaxAttempts)
                            _logger.LogError(ex, "توقف إرسال الحدث {Type} ({Id}) بعد {Attempts} محاولة - يحتاج مراجعة يدوية", message.Type, message.Id, message.Attempts);
                    }

                    message.Error = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
                    await context.SaveChangesAsync(cancellationToken);
                    throw;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
            _logger.LogDebug("أُرسل {Count} حدث من Outbox", messages.Count);
        }

        private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
        {
            if (_channel is { IsOpen: true })
                return _channel;

            _channel = await _rabbit.CreateChannelAsync(cancellationToken);
            await _rabbit.DeclareExchangeAsync(_channel, cancellationToken);
            return _channel;
        }

        private async Task ResetChannelAsync()
        {
            if (_channel == null) return;

            try { await _channel.DisposeAsync(); }
            catch { /* القناة مغلقة أصلاً */ }

            _channel = null;
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            await base.StopAsync(cancellationToken);
            await ResetChannelAsync();
        }
    }
}
