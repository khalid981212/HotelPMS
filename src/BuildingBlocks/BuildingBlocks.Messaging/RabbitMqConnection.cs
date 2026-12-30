using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace BuildingBlocks.Messaging
{
    // اتصال واحد لكل خدمة (Singleton) يُفتح عند أول حاجة، ويُعاد فتحه تلقائياً بعد الانقطاع
    // الخدمة تعمل حتى لو RabbitMQ متوقف: الأحداث تنتظر في Outbox وتُرسل عند عودته
    public sealed class RabbitMqConnection : IAsyncDisposable
    {
        private readonly RabbitMqOptions _options;
        private readonly ILogger<RabbitMqConnection> _logger;
        private readonly SemaphoreSlim _gate = new(1, 1);
        private IConnection? _connection;

        public RabbitMqConnection(IOptions<RabbitMqOptions> options, ILogger<RabbitMqConnection> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public RabbitMqOptions Options => _options;

        public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
        {
            if (_connection is { IsOpen: true })
                return _connection;

            await _gate.WaitAsync(cancellationToken);
            try
            {
                if (_connection is { IsOpen: true })
                    return _connection;

                if (_connection != null)
                    await _connection.DisposeAsync();

                var factory = new ConnectionFactory
                {
                    HostName = _options.HostName,
                    Port = _options.Port,
                    UserName = _options.UserName,
                    Password = _options.Password,
                    VirtualHost = _options.VirtualHost,
                    ClientProvidedName = string.IsNullOrWhiteSpace(_options.ServiceName) ? "hotelpms" : _options.ServiceName,
                    AutomaticRecoveryEnabled = true
                };

                _connection = await factory.CreateConnectionAsync(cancellationToken);
                _logger.LogInformation("تم الاتصال بـ RabbitMQ على {Host}:{Port}", _options.HostName, _options.Port);
                return _connection;
            }
            finally
            {
                _gate.Release();
            }
        }

        // قناة بتأكيد النشر: BasicPublishAsync لا تكتمل إلا بعد أن يستلم RabbitMQ الرسالة، وترمي استثناء إن رفضها
        public async Task<IChannel> CreateChannelAsync(CancellationToken cancellationToken)
        {
            var connection = await GetConnectionAsync(cancellationToken);
            return await connection.CreateChannelAsync(
                new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), cancellationToken);
        }

        // تعريف الـ Exchange (آمن للتكرار)
        public async Task DeclareExchangeAsync(IChannel channel, CancellationToken cancellationToken)
            => await channel.ExchangeDeclareAsync(exchange: _options.Exchange, type: ExchangeType.Topic, durable: true, autoDelete: false,
                cancellationToken: cancellationToken);

        public async ValueTask DisposeAsync()
        {
            if (_connection != null)
                await _connection.DisposeAsync();

            _gate.Dispose();
        }
    }
}
