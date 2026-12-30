using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuildingBlocks.Messaging
{
    // اتصال الخدمة بـ RabbitMQ: انقطاعه «متراجع» لا «متوقف» - الخدمة تعمل والأحداث تنتظر في Outbox
    public sealed class RabbitMqHealthCheck : IHealthCheck
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

        private readonly RabbitMqConnection _connection;

        public RabbitMqHealthCheck(RabbitMqConnection connection)
        {
            _connection = connection;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(Timeout);
                var connection = await _connection.GetConnectionAsync(timeout.Token);
                return connection.IsOpen
                    ? HealthCheckResult.Healthy($"{_connection.Options.HostName}:{_connection.Options.Port}")
                    : new HealthCheckResult(context.Registration.FailureStatus, "الاتصال مغلق - الأحداث تنتظر في Outbox");
            }
            catch (Exception ex)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, "تعذّر الاتصال - الأحداث تنتظر في Outbox", ex);
            }
        }
    }
}
