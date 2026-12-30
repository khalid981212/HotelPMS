using AvailabilityService.Application.Features.Availability.Dtos;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Availability.Queries.SearchAvailability
{
    // ما المتاح في فندق لهذه التواريخ؟ (عام - بلا تسجيل دخول)
    public record SearchAvailabilityQuery(int PropertyId, AvailabilitySearchDto Search) : IQuery<OperationResult<List<RoomTypeAvailabilityDto>>>;
}
