namespace BuildingBlocks.Shared.Services
{
    // برنامج ولاء «نُزُل» (مثل Genius): المستوى من الإقامات المكتملة بحساب الضيف خلال آخر سنتين
    // الخصم يتحمّله الفندق المشارك فقط (لوحة الفندق ثم الأسعار) - نفس القواعد في كل الخدمات
    public static class LoyaltyLevels
    {
        public const int None = 0;
        public const int Level1 = 1;
        public const int Level2 = 2;
        public const int Level3 = 3;

        // الإقامات خلال هذه المدة فقط
        public const int WindowMonths = 24;

        public static int ForStays(int stays) => stays >= 15 ? Level3 : stays >= 5 ? Level2 : stays >= 2 ? Level1 : None;

        // إقامات المستوى (للتقدّم في واجهة الضيف)
        public static int StaysFor(int level) => level switch { Level1 => 2, Level2 => 5, Level3 => 15, _ => 0 };

        public static int? Next(int level) => level < Level3 ? level + 1 : null;

        public static decimal Percent(int level) => level switch { Level1 => 10m, Level2 => 15m, Level3 => 20m, _ => 0m };

        public static string Name(int level) => level == None ? "ضيف" : $"نُزُل {level}";
    }
}
