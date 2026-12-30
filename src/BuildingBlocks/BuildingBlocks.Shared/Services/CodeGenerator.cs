using System.Security.Cryptography;

namespace BuildingBlocks.Shared.Services
{
    // أرقام مقروءة للحجوزات والفواتير
    public static class CodeGenerator
    {
        // حروف بلا التباس (لا O/0 ولا I/1)
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        // HB-261129-4K7Q : بادئة + تاريخ + جزء عشوائي (فريد بفهرس في قاعدة البيانات)
        public static string BookingNumber(string prefix = "HB")
            => $"{prefix}-{DateTime.UtcNow:yyMMdd}-{Random(4)}";

        public static string Random(int length)
        {
            var chars = new char[length];
            for (var i = 0; i < length; i++)
                chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            return new string(chars);
        }
    }
}
