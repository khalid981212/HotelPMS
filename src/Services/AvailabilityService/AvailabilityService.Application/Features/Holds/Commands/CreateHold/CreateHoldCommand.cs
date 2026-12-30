using AvailabilityService.Application.Features.Holds.Dtos;
using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Holds.Commands.CreateHold
{
    // حجز الغرف مؤقتاً (15 دقيقة) أثناء إتمام الحجز والدفع - كل الليالي أو لا شيء
    public record CreateHoldCommand(HoldRequestDto Dto, ActorInfo Actor) : ICommand<OperationResult<HoldDto>>, ITransactionalCommand;
}
