using AvailabilityService.Application.Features.Reports.Dtos;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;

namespace AvailabilityService.Application.Features.Reports.Queries.GetOccupancy
{
    // تقرير الإشغال لفندق أو للمنصة كلها (Scope null) - from / to شاملان
    public record GetOccupancyReportQuery(ReportRangeDto Range, int? Scope) : IQuery<OperationResult<OccupancyReportDto>>;
}
