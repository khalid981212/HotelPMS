using AvailabilityService.Application.Features.Channels.Dtos;
using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Application.Features.Channels.Queries.GetChannelLinks
{
    // أنواع الغرف وروابط قنواتها للفندق (null = لا صلاحية)
    public record GetChannelLinksQuery(int PropertyId, int? Scope) : IQuery<ChannelsOverviewDto?>;
}
