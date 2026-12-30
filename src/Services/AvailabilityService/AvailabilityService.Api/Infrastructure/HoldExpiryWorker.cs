using AvailabilityService.Application.Features.Holds.Commands.ExpireHolds;
using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Api.Infrastructure
{
    // كل دقيقة: الحجوزات المؤقتة المنتهية تُحرَّر غرفها (الضيف ترك صفحة الدفع مثلاً)
    public sealed class HoldExpiryWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<HoldExpiryWorker> _logger;

        public HoldExpiryWorker(IServiceScopeFactory scopeFactory, ILogger<HoldExpiryWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    await sender.Send(new ExpireHoldsCommand(), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "فشل تحرير الحجوزات المؤقتة المنتهية");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }
    }
}
