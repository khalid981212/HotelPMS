using AvailabilityService.Api.Infrastructure;
using AvailabilityService.Application.Features.Channels.Commands.DeleteChannelLink;
using AvailabilityService.Application.Features.Channels.Commands.ExportCalendar;
using AvailabilityService.Application.Features.Channels.Commands.RegenerateToken;
using AvailabilityService.Application.Features.Channels.Commands.SaveChannelLink;
using AvailabilityService.Application.Features.Channels.Commands.SyncChannels;
using AvailabilityService.Application.Features.Channels.Dtos;
using AvailabilityService.Application.Features.Channels.Queries.GetChannelLinks;
using BuildingBlocks.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AvailabilityService.Api.Controllers.V1
{
    /// <summary>الربط مع القنوات الأخرى (Airbnb · Booking.com · Vrbo ...) عبر تقويمات iCal</summary>
    [Route("api/v1/availability")]
    public class ChannelsController : AvailabilityControllerBase
    {
        [HttpGet("{propertyId:int}/channels")]
        [Authorize(Roles = RoleType.Staff)]
        public async Task<IActionResult> List(int propertyId, CancellationToken cancellationToken)
        {
            var list = await Sender.Send(new GetChannelLinksQuery(propertyId, Scope), cancellationToken);
            return list == null ? Denied() : Ok(list);
        }

        [HttpPost("{propertyId:int}/channels")]
        [Authorize(Roles = RoleType.Managers)]
        public async Task<IActionResult> Create(int propertyId, [FromBody] ChannelLinkFormDto dto, CancellationToken cancellationToken)
        {
            dto.Id = null;
            return FromResult(await Sender.Send(new SaveChannelLinkCommand(propertyId, dto, Actor, Scope), cancellationToken));
        }

        [HttpPut("{propertyId:int}/channels/{id:int}")]
        [Authorize(Roles = RoleType.Managers)]
        public async Task<IActionResult> Update(int propertyId, int id, [FromBody] ChannelLinkFormDto dto, CancellationToken cancellationToken)
        {
            dto.Id = id;
            return FromResult(await Sender.Send(new SaveChannelLinkCommand(propertyId, dto, Actor, Scope), cancellationToken));
        }

        [HttpDelete("{propertyId:int}/channels/{id:int}")]
        [Authorize(Roles = RoleType.Managers)]
        public async Task<IActionResult> Delete(int propertyId, int id, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new DeleteChannelLinkCommand(propertyId, id, Actor, Scope), cancellationToken));

        /// <summary>تزامن الآن (بدل انتظار الدورة)</summary>
        [HttpPost("{propertyId:int}/channels/{id:int}/sync")]
        [Authorize(Roles = RoleType.Staff)]
        public async Task<IActionResult> Sync(int propertyId, int id, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new SyncChannelCommand(propertyId, id, Scope), cancellationToken));

        /// <summary>رابط تصدير جديد (القديم يتوقف)</summary>
        [HttpPost("{propertyId:int}/channels/{id:int}/token")]
        [Authorize(Roles = RoleType.Managers)]
        public async Task<IActionResult> Token(int propertyId, int id, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new RegenerateTokenCommand(propertyId, id, Actor, Scope), cancellationToken));

        /// <summary>تقويمنا للقناة: الليالي غير المتاحة لنوع الغرفة (تقرأه القناة دورياً)</summary>
        [HttpGet("ical/{token}.ics")]
        [AllowAnonymous]
        [EnableRateLimiting("public")]
        public async Task<IActionResult> Export(string token, CancellationToken cancellationToken)
        {
            if (token.Length != 48) return NotFound();
            var calendar = await Sender.Send(new ExportCalendarCommand(token), cancellationToken);
            return calendar == null ? NotFound() : Content(calendar, "text/calendar; charset=utf-8");
        }
    }
}
