using AvailabilityService.Infrastructure.Data;
using AvailabilityService.Infrastructure.WebInitialization;
using BuildingBlocks.Infrastructure;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace AvailabilityService.Infrastructure
{
    // Infrastructure ما يعرف شي عن الكنترولرات - بس يسجّل قاعدة البيانات والتهيئة
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureLayer(this IServiceCollection services, string connectionString)
        {
            services.AddServiceDatabase<AvailabilityDbContext>(connectionString);
            services.AddScoped<IWebInitialization, AvailabilityInitializer>();

            return services;
        }
    }
}
