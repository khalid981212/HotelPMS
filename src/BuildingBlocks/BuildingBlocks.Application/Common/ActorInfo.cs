namespace BuildingBlocks.Application.Common
{
    // من نفّذ العملية - يُمرَّر داخل الـ Command (CreatedBy / UpdatedBy / سجل التدقيق)
    public record ActorInfo(string? UserId, string? UserName, string? IpAddress)
    {
        public static ActorInfo System { get; } = new(null, "النظام", null);
    }
}
