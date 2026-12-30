using AvailabilityService.Api.Infrastructure;
using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Availability.Commands.SetStopSell;
using AvailabilityService.Application.Features.Availability.Dtos;
using AvailabilityService.Application.Features.Availability.Queries.GetCalendar;
using AvailabilityService.Application.Features.Availability.Queries.SearchAvailability;
using BuildingBlocks.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AvailabilityService.Api.Controllers.V1
{
    /// <summary>الإتاحة: البحث العام، تقويم الإشغال، إيقاف البيع</summary>
    [Route("api/v1/availability/{propertyId:int}")]
    public class AvailabilityController : AvailabilityControllerBase
    {
        /// <summary>الغرف المتاحة لهذه التواريخ (checkIn=2026-12-10&amp;checkOut=2026-12-13&amp;adults=2&amp;rooms=1)</summary>
        [HttpGet("")]
        [AllowAnonymous]
        [EnableRateLimiting("public")]
        public async Task<IActionResult> Search(int propertyId, [FromQuery] AvailabilitySearchDto search, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new SearchAvailabilityQuery(propertyId, search), cancellationToken));

        /// <summary>تقويم الإشغال لكل نوع غرفة (from / to شاملان، أقصى 93 يوماً)</summary>
        [HttpGet("calendar")]
        [Authorize(Roles = RoleType.Staff)]
        public async Task<IActionResult> Calendar(int propertyId, [FromQuery] CalendarQueryDto query, CancellationToken cancellationToken)
        {
            var result = await Sender.Send(new GetCalendarQuery(propertyId, query, Scope), cancellationToken);
            return !result.IsSuccess && result.Message == AvailabilityAccess.Denied ? Denied() : FromResult(result);
        }

        /// <summary>إيقاف / فتح البيع لنوع غرفة في نطاق تواريخ</summary>
        [HttpPut("stop-sell")]
        [Authorize(Roles = RoleType.Managers)]
        public async Task<IActionResult> StopSell(int propertyId, [FromBody] StopSellDto dto, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new SetStopSellCommand(propertyId, dto, Actor, Scope), cancellationToken));
    }
}
