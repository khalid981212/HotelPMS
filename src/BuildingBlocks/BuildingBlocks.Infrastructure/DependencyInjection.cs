using BuildingBlocks.Domain.IUnitOfWork;
using BuildingBlocks.Infrastructure.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Infrastructure
{
    // تسجيل قاعدة بيانات الخدمة: DbContext + UnitOfWork + صمام الحذف
    public static class DependencyInjection
    {
        public static IServiceCollection AddServiceDatabase<TContext>(this IServiceCollection services, string connectionString,
            Action<SoftDeleteOptions>? configureSoftDelete = null) where TContext : DbContext
        {
            var softDeleteOptions = new SoftDeleteOptions();
            configureSoftDelete?.Invoke(softDeleteOptions);

            // صمام أمان الحذف: أي Remove() غير صريح على BaseEntity يتحول إلى Soft Delete
            services.AddSingleton(softDeleteOptions);
            services.AddSingleton<SoftDeleteInterceptor>();

            // سجل التدقيق لكل تعديل (بعد صمام الحذف ليرى الحذف المؤقت كما سيُحفظ)
            services.AddHttpContextAccessor();
            services.AddSingleton<AuditInterceptor>();

            services.AddDbContext<TContext>((sp, options) =>
                options.UseSqlServer(connectionString)
                       .AddInterceptors(sp.GetRequiredService<SoftDeleteInterceptor>(), sp.GetRequiredService<AuditInterceptor>())
                       // فرق بين النموذج وآخر Migration: تحذير في السجل بدل إيقاف التشغيل
                       .ConfigureWarnings(w => w.Log(RelationalEventId.PendingModelChangesWarning)));

            services.AddScoped<IUnitOfWork, BuildingBlocks.Infrastructure.UnitOfWork.UnitOfWork<TContext>>();

            return services;
        }
    }
}
