using AvailabilityService.Application.Common;
using BuildingBlocks.Application;
using Microsoft.Extensions.DependencyInjection;

namespace AvailabilityService.Application
{
    // تسجيل طبقة الأعمال - كل Command/Query/Handler في هذا المشروع يُسجَّل تلقائياً
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
        {
            services.AddCaching();
            services.AddMediator(typeof(DependencyInjection).Assembly);

            services.AddScoped<InventoryDays>();
            services.AddScoped<ChannelSynchronizer>();

            return services;
        }
    }
}
