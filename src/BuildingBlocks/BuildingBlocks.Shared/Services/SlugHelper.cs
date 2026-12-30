using System.Text;
using System.Text.RegularExpressions;

namespace BuildingBlocks.Shared.Services
{
    // Slug يدعم العربية: يبقي الحروف العربية واللاتينية والأرقام ويحوّل الباقي لشرطة
    public static partial class SlugHelper
    {
        public static string Generate(string? text, int maxLength = 120)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Guid.NewGuid().ToString("N")[..8];

            var normalized = RemoveArabicDiacritics(text.Trim().ToLowerInvariant());

            var sb = new StringBuilder(normalized.Length);
            foreach (var ch in normalized)
            {
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
                else sb.Append('-');
            }

            var slug = MultiDash().Replace(sb.ToString(), "-").Trim('-');

            if (slug.Length > maxLength)
                slug = slug[..maxLength].Trim('-');

            return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
        }

        private static string RemoveArabicDiacritics(string text)
            => Diacritics().Replace(text, string.Empty).Replace("ـ", string.Empty);

        [GeneratedRegex("-{2,}")]
        private static partial Regex MultiDash();

        [GeneratedRegex("[\u064B-\u065F\u0670]")]
        private static partial Regex Diacritics();
    }
}
