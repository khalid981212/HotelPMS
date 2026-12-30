using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Channels.Commands.RegenerateToken
{
    // رابط تصدير جديد (القديم يتوقف فوراً) - عند تسريب الرابط
    public record RegenerateTokenCommand(int PropertyId, int Id, ActorInfo Actor, int? Scope) : ICommand<OperationResult<string>>;
}
