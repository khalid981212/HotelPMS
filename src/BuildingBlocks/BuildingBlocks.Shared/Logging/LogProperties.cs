namespace BuildingBlocks.Shared.Logging
{
    // أسماء الخصائص المشتركة بين من يكتب السجل (المعترض والخدمات) ومن يقرؤه (البوابة)
    public static class LogProperties
    {
        public const string LogType = "LogType";
        public const string UserId = "UserId";
        public const string UserName = "UserName";
        public const string Entity = "AuditEntity";
        public const string EntityKey = "AuditKey";
        public const string Action = "AuditAction";
        public const string Changes = "AuditChanges";
    }

    public static class LogTypes
    {
        public const string Audit = "Audit";
        public const string Error = "Error";
        public const string Warning = "Warning";
    }
}
