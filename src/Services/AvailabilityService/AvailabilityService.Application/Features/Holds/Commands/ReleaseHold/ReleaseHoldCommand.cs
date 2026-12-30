using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Application.Features.Holds.Commands.ReleaseHold
{
    // إلغاء حجز مؤقت قبل الدفع (الضيف تراجع / فشل الدفع) - الغرف تعود فوراً
    public record ReleaseHoldCommand(string Code, ActorInfo Actor) : ICommand, ITransactionalCommand;
}
