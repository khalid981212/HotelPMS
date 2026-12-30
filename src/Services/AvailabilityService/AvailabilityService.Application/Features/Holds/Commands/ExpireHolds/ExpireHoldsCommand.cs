using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Holds.Commands.ExpireHolds
{
    // يُستدعى كل دقيقة من الخلفية: الحجوزات المؤقتة المنتهية تُحرَّر غرفها - يرجع عدد ما حُرّر
    public record ExpireHoldsCommand() : ICommand<OperationResult<int>>, ITransactionalCommand;
}
