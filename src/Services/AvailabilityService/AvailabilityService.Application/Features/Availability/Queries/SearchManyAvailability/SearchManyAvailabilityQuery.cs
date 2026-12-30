using AvailabilityService.Application.Features.Availability.Dtos;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Availability.Queries.SearchManyAvailability
{
    // إتاحة عدة منشآت لنفس الإقامة (حتى 100) - المنشآت بلا أي نوع متاح لا تُرجع
    public record SearchManyAvailabilityQuery(MultiAvailabilitySearchDto Search) : IQuery<OperationResult<List<PropertyAvailabilityDto>>>;
}
