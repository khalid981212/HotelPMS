namespace BuildingBlocks.Shared.Services
{
    public static class EntityStatus
    {
        public const int Inactive = 0;
        public const int Active = 1;

        public static string GetName(int status) => status == Active ? "مفعّل" : "معطّل";
    }
}
