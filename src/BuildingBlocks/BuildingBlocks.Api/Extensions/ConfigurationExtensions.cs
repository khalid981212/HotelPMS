using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace BuildingBlocks.Api.Extensions
{
    public static class ConfigurationExtensions
    {
        // عنوان خدمة أو رابط من الإعدادات. في التطوير يرجع للعنوان المحلي إن غاب،
        // وعلى السيرفر يوقف التشغيل برسالة واضحة بدل الاتصال بـ localhost بصمت
        public static string Required(this IConfiguration configuration, IHostEnvironment environment, string key, string developmentDefault)
        {
            var value = configuration[key];
            if (!string.IsNullOrWhiteSpace(value)) return value;
            if (environment.IsDevelopment()) return developmentDefault;
            throw new InvalidOperationException($"الإعداد «{key}» غير مضبوط - أضفه إلى appsettings أو متغيرات البيئة");
        }
    }
}
