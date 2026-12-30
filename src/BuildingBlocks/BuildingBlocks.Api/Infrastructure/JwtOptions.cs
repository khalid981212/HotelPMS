using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace BuildingBlocks.Api.Infrastructure
{
    // نفس الإعدادات في كل الخدمات - خدمة Identity تُصدر والباقي يتحقق فقط
    public class JwtOptions
    {
        public string Issuer { get; set; } = "hotel-identity";
        public string Audience { get; set; } = "hotel-pms";
        public string Key { get; set; } = string.Empty;
        public int AccessTokenMinutes { get; set; } = 60;
        public int RefreshTokenDays { get; set; } = 60;

        public static SymmetricSecurityKey SigningKey(JwtOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.Key) || Encoding.UTF8.GetByteCount(options.Key) < 32)
                throw new InvalidOperationException("Jwt:Key فارغ أو أقصر من 32 حرفاً - ضعه في appsettings (نفس المفتاح في كل الخدمات)");

            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key));
        }
    }
}
