namespace BuildingBlocks.Shared.Services
{
    // صلاحيات موظف الفندق: ما يراه ويعمل عليه من اللوحة
    // مدير المنصة ومدير الفندق يملكان كل شيء دائماً - الصلاحيات تخص دور الموظف فقط
    // تُحمل في الرمز (claim «perm» لكل صلاحية) وتفرضها البوابة على مسارات الخدمات، واللوحة على صفحاتها
    public static class StaffPermission
    {
        public const string ClaimType = "perm";

        public const string FrontDesk = "frontdesk";
        public const string Reservations = "reservations";
        public const string Housekeeping = "housekeeping";
        public const string Payments = "payments";
        public const string Rates = "rates";
        public const string Reviews = "reviews";
        public const string Reports = "reports";

        public sealed record Info(string Key, string Name, string Description, string Icon);

        public static readonly IReadOnlyList<Info> All = new List<Info>
        {
            new(FrontDesk, "الاستقبال", "الوصول والمغادرة، تسجيل الدخول والخروج، الضيوف المقيمون", "fas fa-bell-concierge"),
            new(Reservations, "الحجوزات", "قائمة الحجوزات وتفاصيلها، التأكيد وعدم الحضور، رسائل الضيوف", "fas fa-calendar-check"),
            new(Housekeeping, "التدبير المنزلي", "حالة الغرف ومهام التنظيف والصيانة", "fas fa-broom"),
            new(Payments, "المدفوعات", "عرض المدفوعات وتسجيل الدفع في الفندق", "fas fa-credit-card"),
            new(Rates, "الأسعار والإتاحة", "عرض الأسعار والمواسم والتقويم ومزامنة القنوات (التعديل للمدير)", "fas fa-tags"),
            new(Reviews, "التقييمات", "قراءة تقييمات الضيوف والرد عليها", "fas fa-star"),
            new(Reports, "التقارير", "الإيراد والإشغال والحجوزات - أرقام الفندق المالية", "fas fa-chart-column")
        };

        // قوالب جاهزة لاختيار سريع في صفحة الموظفين
        public static readonly IReadOnlyDictionary<string, string[]> Presets = new Dictionary<string, string[]>
        {
            ["موظف استقبال"] = new[] { FrontDesk, Reservations, Payments, Rates },
            ["تدبير منزلي"] = new[] { Housekeeping },
            ["محاسب"] = new[] { Reservations, Payments, Reports },
            ["مدير مناوب"] = new[] { FrontDesk, Reservations, Housekeeping, Payments, Rates, Reviews, Reports }
        };

        // الموظف القديم (قبل الصلاحيات) يبقى بما كان يملكه
        public static readonly string[] Default = { FrontDesk, Reservations, Housekeeping, Payments, Rates, Reviews };

        public static bool IsValid(string key) => All.Any(p => p.Key == key);

        // التخزين: مفاتيح مفصولة بفاصلة · null = الافتراضي
        public static IReadOnlyList<string> Parse(string? stored)
            => stored == null
                ? Default
                : stored.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(IsValid).Distinct().ToList();

        public static string Join(IEnumerable<string>? keys)
            => string.Join(",", (keys ?? Array.Empty<string>()).Select(k => k.Trim().ToLowerInvariant()).Where(IsValid).Distinct()
                .OrderBy(k => All.ToList().FindIndex(p => p.Key == k)));
    }
}
