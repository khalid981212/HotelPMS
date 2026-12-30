using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Application.Features.Holds.Commands.CancelBooking
{
    // إلغاء حجز مؤكد: Booked ينقص والغرف تعود للبيع
    public record CancelBookingCommand(string Code, ActorInfo Actor, int? Scope) : ICommand, ITransactionalCommand;
}
