using System.Security.Claims;
using BuildingBlocks.Application.Common;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Api.Infrastructure
{
    public sealed class CurrentUser : ICurrentUser
    {
        // نفس أسماء الـ Claims التي تصدرها خدمة Identity
        public const string PropertyIdClaim = "property_id";

        private readonly IHttpContextAccessor _accessor;

        public CurrentUser(IHttpContextAccessor accessor)
        {
            _accessor = accessor;
        }

        private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

        public string? UserId => Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        public string? UserName => Principal?.FindFirstValue(ClaimTypes.Name);
        public string? IpAddress => _accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
        public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

        public int? PropertyId => int.TryParse(Principal?.FindFirstValue(PropertyIdClaim), out var id) ? id : null;

        public ActorInfo Actor => new(UserId, UserName, IpAddress);
    }
}
