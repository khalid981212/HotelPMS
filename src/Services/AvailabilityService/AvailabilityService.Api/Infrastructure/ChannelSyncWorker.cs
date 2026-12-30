using AvailabilityService.Application.Features.Channels.Commands.SyncChannels;
using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Api.Infrastructure
{
    // كل دقيقة: الروابط التي مضى على تزامنها 15 دقيقة تُجلب تقاويمها (Airbnb وغيرها تحدّث تقاويمها كل بضع دقائق)
    public sealed class ChannelSyncWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ChannelSyncWorker> _logger;

        public ChannelSyncWorker(IServiceScopeFactory scopeFactory, ILogger<ChannelSyncWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // مهلة بعد التشغيل حتى تجهز قاعدة البيانات والخدمات
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    var synced = await sender.Send(new SyncDueChannelsCommand(), stoppingToken);
                    if (synced > 0) _logger.LogInformation("تزامن {Count} رابط قناة", synced);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "فشل تزامن القنوات");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }
    }
}
