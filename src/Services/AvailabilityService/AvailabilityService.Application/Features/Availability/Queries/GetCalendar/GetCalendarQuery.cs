using AvailabilityService.Application.Features.Availability.Dtos;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Availability.Queries.GetCalendar
{
    // تقويم الإشغال للداشبورد: لكل نوع غرفة ولكل ليلة (محجوز، مؤقت، متاح، موقوف)
    public record GetCalendarQuery(int PropertyId, CalendarQueryDto Query, int? Scope) : IQuery<OperationResult<List<CalendarRowDto>>>;
}
