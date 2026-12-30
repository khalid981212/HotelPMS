using AvailabilityService.Api.Infrastructure;
using AvailabilityService.Application.Features.Availability.Dtos;
using AvailabilityService.Application.Features.Availability.Queries.SearchManyAvailability;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AvailabilityService.Api.Controllers.V1
{
    /// <summary>بحث السوق: إتاحة عدة منشآت لنفس الإقامة (نتائج البحث بالتواريخ)</summary>
    [Route("api/v1/availability/search")]
    public class MarketAvailabilityController : AvailabilityControllerBase
    {
        /// <summary>propertyIds=1&amp;propertyIds=2&amp;checkIn=2026-12-10&amp;checkOut=2026-12-13&amp;adults=2&amp;rooms=1 - حتى 100 منشأة</summary>
        [HttpGet("")]
        [AllowAnonymous]
        [EnableRateLimiting("public")]
        public async Task<IActionResult> Search([FromQuery] MultiAvailabilitySearchDto search, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new SearchManyAvailabilityQuery(search), cancellationToken));
    }
}
