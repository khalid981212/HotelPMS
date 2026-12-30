using AvailabilityService.Application.Features.Availability.Dtos;
using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Application.Features.Availability.Commands.SetStopSell
{
    // إيقاف / فتح البيع لنوع غرفة في نطاق تواريخ (صيانة، حدث خاص، حجز خارجي)
    public record SetStopSellCommand(int PropertyId, StopSellDto Dto, ActorInfo Actor, int? Scope) : ICommand, ITransactionalCommand;
}
