using AvailabilityService.Application.Features.Channels.Dtos;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Channels.Commands.SyncChannels
{
    // تزامن رابط واحد الآن (من اللوحة)
    public record SyncChannelCommand(int PropertyId, int Id, int? Scope) : ICommand<OperationResult<ChannelSyncResultDto>>;

    // العامل كل دقيقة: الروابط المفعّلة التي مضى على تزامنها 15 دقيقة (عدد محدود بكل دورة)
    public record SyncDueChannelsCommand(int Batch = 20) : ICommand<int>;
}
