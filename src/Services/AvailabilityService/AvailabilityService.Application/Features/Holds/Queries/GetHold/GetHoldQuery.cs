using AvailabilityService.Application.Features.Holds.Dtos;
using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Application.Features.Holds.Queries.GetHold
{
    public record GetHoldQuery(string Code) : IQuery<HoldDto?>;
}
