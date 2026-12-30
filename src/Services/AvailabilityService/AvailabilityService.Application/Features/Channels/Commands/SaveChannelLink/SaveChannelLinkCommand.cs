using AvailabilityService.Application.Features.Channels.Dtos;
using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Channels.Commands.SaveChannelLink
{
    // ربط نوع غرفة بقناة: إضافة أو تعديل، ويتزامن فوراً
    public record SaveChannelLinkCommand(int PropertyId, ChannelLinkFormDto Dto, ActorInfo Actor, int? Scope) : ICommand<OperationResult<ChannelSyncResultDto>>;
}
