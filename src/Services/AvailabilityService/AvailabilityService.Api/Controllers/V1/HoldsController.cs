using AvailabilityService.Api.Infrastructure;
using AvailabilityService.Application.Features.Holds.Commands.CancelBooking;
using AvailabilityService.Application.Features.Holds.Commands.ConfirmHold;
using AvailabilityService.Application.Features.Holds.Commands.CreateHold;
using AvailabilityService.Application.Features.Holds.Commands.ReleaseHold;
using AvailabilityService.Application.Features.Holds.Dtos;
using AvailabilityService.Application.Features.Holds.Queries.GetHold;
using BuildingBlocks.Shared.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AvailabilityService.Api.Controllers.V1
{
    /// <summary>الحجز المؤقت للغرف: إنشاء ثم تأكيد بعد الدفع، أو تحرير، أو انتهاء تلقائي بعد 15 دقيقة</summary>
    /// <remarks>تستدعيها خدمة الحجوزات برمز خدمة (دور Service)، أو موظفو الفندق</remarks>
    [Route("api/v1/availability/holds")]
    [Authorize(Roles = RoleType.Staff)]
    public class HoldsController : AvailabilityControllerBase
    {
        [HttpPost("")]
        public async Task<IActionResult> Create([FromBody] HoldRequestDto dto, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new CreateHoldCommand(dto, Actor), cancellationToken));

        [HttpGet("{code}")]
        public async Task<IActionResult> Get(string code, CancellationToken cancellationToken)
            => OkOrNotFound(await Sender.Send(new GetHoldQuery(code), cancellationToken), "الحجز المؤقت غير موجود");

        /// <param name="code">رمز الحجز المؤقت</param>
        /// <param name="reference">رقم الحجز في خدمة الحجوزات (اختياري)</param>
        /// <param name="cancellationToken">إلغاء الطلب</param>
        [HttpPost("{code}/confirm")]
        public async Task<IActionResult> Confirm(string code, string? reference = null, CancellationToken cancellationToken = default)
            => FromResult(await Sender.Send(new ConfirmHoldCommand(code, reference, Actor), cancellationToken));

        [HttpPost("{code}/release")]
        public async Task<IActionResult> Release(string code, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new ReleaseHoldCommand(code, Actor), cancellationToken));

        /// <summary>إلغاء حجز مؤكد وإعادة غرفه للبيع (موظفو الفندق)</summary>
        [HttpPost("{code}/cancel")]
        [Authorize(Roles = RoleType.Staff)]
        public async Task<IActionResult> Cancel(string code, CancellationToken cancellationToken)
            => FromResult(await Sender.Send(new CancelBookingCommand(code, Actor, Scope), cancellationToken));
    }
}
