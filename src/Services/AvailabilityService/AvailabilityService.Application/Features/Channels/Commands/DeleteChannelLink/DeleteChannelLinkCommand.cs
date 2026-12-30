using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Application.Features.Channels.Commands.DeleteChannelLink
{
    // حذف الرابط: حجوزات القناة تُزال من الإتاحة ورابط التصدير يتوقف
    public record DeleteChannelLinkCommand(int PropertyId, int Id, ActorInfo Actor, int? Scope) : ICommand;
}
