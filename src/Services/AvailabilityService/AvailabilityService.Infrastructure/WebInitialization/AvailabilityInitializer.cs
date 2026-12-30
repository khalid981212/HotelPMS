using AvailabilityService.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AvailabilityService.Infrastructure.WebInitialization
{
    // التهيئة عند التشغيل: المايجريشن فقط - المخزون يصل من خدمة الفنادق عبر الأحداث
    public class AvailabilityInitializer : IWebInitialization
    {
        private readonly AvailabilityDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AvailabilityInitializer> _logger;

        public AvailabilityInitializer(AvailabilityDbContext context, IConfiguration configuration, ILogger<AvailabilityInitializer> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            if (!_configuration.GetValue("Database:MigrateOnStartup", true))
                return;

            if (!_context.Database.GetMigrations().Any())
            {
                _logger.LogWarning("لا توجد Migrations لخدمة الإتاحة بعد - شغّل: Add-Migration Initial (راجع README)");
                return;
            }

            await _context.Database.MigrateAsync();
        }
    }
}
