using AvailabilityService.Application.Features.Holds.Dtos;
using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Holds.Commands.ConfirmHold
{
    // تأكيد الحجز المؤقت بعد الدفع: ينتقل العدد من Held إلى Booked
    public record ConfirmHoldCommand(string Code, string? Reference, ActorInfo Actor) : ICommand<OperationResult<HoldDto>>, ITransactionalCommand;
}
