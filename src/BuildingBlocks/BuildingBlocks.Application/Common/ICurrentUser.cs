namespace BuildingBlocks.Application.Common
{
    // المستخدم الحالي من الـ JWT - تنفيذه في BuildingBlocks.Api (HttpContext)
    public interface ICurrentUser
    {
        string? UserId { get; }
        string? UserName { get; }
        string? IpAddress { get; }
        bool IsAuthenticated { get; }
        bool IsInRole(string role);

        // الفندق الذي يعمل عليه المستخدم (Claim: property_id) - null لمدير المنصة
        int? PropertyId { get; }

        ActorInfo Actor { get; }
    }
}
