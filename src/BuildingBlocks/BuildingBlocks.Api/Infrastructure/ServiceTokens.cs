using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BuildingBlocks.Shared.Services;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BuildingBlocks.Api.Infrastructure
{
    // رمز خدمة-لخدمة: خدمة الحجوزات تستدعي الإتاحة والأسعار باسمها هي (لا باسم الضيف)
    // دور Service + property_id للفندق المعني فقط، وعمره دقيقتان - نفس مفتاح JWT المشترك
    public sealed class ServiceTokens
    {
        private readonly JwtOptions _options;

        public ServiceTokens(IOptions<JwtOptions> options)
        {
            _options = options.Value;
        }

        public string Create(string serviceName, int propertyId)
        {
            var now = DateTime.UtcNow;
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, $"service:{serviceName}"),
                new Claim(ClaimTypes.Name, serviceName),
                new Claim(ClaimTypes.Role, RoleType.ServiceRole),
                new Claim(CurrentUser.PropertyIdClaim, propertyId.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                notBefore: now,
                expires: now.AddMinutes(2),
                signingCredentials: new SigningCredentials(JwtOptions.SigningKey(_options), SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
