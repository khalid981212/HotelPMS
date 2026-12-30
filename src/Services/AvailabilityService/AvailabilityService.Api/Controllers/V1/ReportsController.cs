using AvailabilityService.Api.Infrastructure;
using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Reports.Dtos;
using AvailabilityService.Application.Features.Reports.Queries.GetOccupancy;
using BuildingBlocks.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AvailabilityService.Api.Controllers.V1
{
    /// <summary>تقارير الإتاحة: نسبة الإشغال لفندق أو للمنصة</summary>
    [Route("api/v1/availability/reports")]
    [Authorize(Roles = RoleType.Staff)]
    public class ReportsController : AvailabilityControllerBase
    {
        /// <summary>الإشغال (propertyId، from، to) - مدير المنصة بلا propertyId = كل الفنادق</summary>
        [HttpGet("occupancy")]
        public async Task<IActionResult> Occupancy([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
        {
            var result = await Sender.Send(new GetOccupancyReportQuery(range, Scope), cancellationToken);
            return !result.IsSuccess && result.Message == AvailabilityAccess.Denied ? Denied() : FromResult(result);
        }
    }
}
