using AvailabilityService.Application.Common;
using BuildingBlocks.Api.Infrastructure;
using BuildingBlocks.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace AvailabilityService.Api.Infrastructure
{
    // أساس كنترولرات خدمة الإتاحة: نطاق المستخدم (Scope) لعزل الفنادق
    public abstract class AvailabilityControllerBase : ApiControllerBase
    {
        // null = مدير المنصة، رقم = فندق المستخدم، 0 = إداري بلا فندق
        protected int? Scope => CurrentUser.IsInRole(RoleType.AdminRole) ? null : CurrentUser.PropertyId ?? 0;

        protected IActionResult Denied() => Fail(AvailabilityAccess.Denied, 403);
    }
}
