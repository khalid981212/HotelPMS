using System.Text;

namespace BuildingBlocks.Shared.Services
{
    public static class PhoneHelper
    {
        // يحوّل الأرقام العربية إلى لاتينية ويزيل المسافات والرموز - 05xxxxxxxx أو +9665xxxxxxxx
        public static string Normalize(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return string.Empty;

            var sb = new StringBuilder();
            foreach (var ch in phone.Trim())
            {
                if (ch >= '٠' && ch <= '٩') sb.Append((char)('0' + (ch - '٠')));
                else if (ch >= '۰' && ch <= '۹') sb.Append((char)('0' + (ch - '۰')));
                else if (char.IsDigit(ch) || (ch == '+' && sb.Length == 0)) sb.Append(ch);
            }
            return sb.ToString();
        }

        // للواتساب: أرقام فقط بالصيغة الدولية (9665xxxxxxxx) - رقم سعودي محلي يُحوَّل تلقائياً
        public static string ToWhatsApp(string? phone)
        {
            var digits = Normalize(phone).TrimStart('+');
            if (digits.StartsWith("00")) digits = digits[2..];
            if (digits.StartsWith("05") && digits.Length == 10) digits = "966" + digits[1..];
            return digits;
        }

        public static string WhatsAppLink(string? phone, string? message = null)
        {
            var number = ToWhatsApp(phone);
            return string.IsNullOrEmpty(message)
                ? $"https://wa.me/{number}"
                : $"https://wa.me/{number}?text={Uri.EscapeDataString(message)}";
        }
    }
}
