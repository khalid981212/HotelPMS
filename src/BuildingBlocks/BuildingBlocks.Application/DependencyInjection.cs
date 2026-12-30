using System.Reflection;
using BuildingBlocks.Application.Behaviors;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Shared.Caching;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Application
{
    // تسجيل الوسيط وكل الـ Handlers من طبقة Application الخاصة بكل خدمة
    public static class DependencyInjection
    {
        public static IServiceCollection AddMediator(this IServiceCollection services, params Assembly[] assemblies)
        {
            services.AddScoped<ISender, Sender>();

            var handlerInterface = typeof(IRequestHandler<,>);

            foreach (var assembly in assemblies.Distinct())
            {
                var handlers = assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

                foreach (var implementation in handlers)
                {
                    foreach (var service in implementation.GetInterfaces()
                                 .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterface))
                    {
                        services.AddScoped(service, implementation);
                    }
                }
            }

            // السلوكيات (الترتيب مهم: الأول هو الأبعد)
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

            return services;
        }

        // سيرفر واحد لكل خدمة الآن: كاش في الذاكرة. عند التوسع يُستبدل بتطبيق Redis لنفس الواجهة
        public static IServiceCollection AddCaching(this IServiceCollection services)
        {
            services.AddMemoryCache();
            services.AddSingleton<ICacheService, InMemoryCacheService>();
            return services;
        }
    }
}
