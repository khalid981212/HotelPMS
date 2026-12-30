using System.Runtime.CompilerServices;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Infrastructure.Interceptors
{
    // صمام أمان الحذف: أي Remove() على BaseEntity يتحول تلقائياً إلى Soft Delete،
    // فخطأ مطوّر (context.Remove بالغلط) لا يمسح بيانات تجارية من قاعدة البيانات.
    //
    // الحذف الفعلي مسموح فقط في ثلاث حالات صريحة:
    // 1. Repository.HardDelete / HardDeleteRange: يعلّم الكيان قبل حذفه (AllowHardDelete)
    // 2. جداول الربط والبيانات المؤقتة - كل خدمة تحددها في SoftDeleteOptions
    // 3. Repository.HardDeleteWhereAsync: ExecuteDelete لا يمر بالـ ChangeTracker أصلاً
    public sealed class SoftDeleteInterceptor : SaveChangesInterceptor
    {
        private static readonly ConditionalWeakTable<object, object> ExplicitHardDeletes = new();
        private static readonly object Marker = new();

        private readonly SoftDeleteOptions _options;
        private readonly ILogger<SoftDeleteInterceptor> _logger;

        public SoftDeleteInterceptor(SoftDeleteOptions options, ILogger<SoftDeleteInterceptor> logger)
        {
            _options = options;
            _logger = logger;
        }

        public static void AllowHardDelete(object entity) => ExplicitHardDeletes.AddOrUpdate(entity, Marker);

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            ConvertDeletes(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            ConvertDeletes(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void ConvertDeletes(DbContext? context)
        {
            if (context is null) return;

            var deleted = context.ChangeTracker.Entries<BaseEntity>()
                .Where(e => e.State == EntityState.Deleted)
                .ToList();
            if (deleted.Count == 0) return;

            var batchHasExplicitHardDelete = deleted.Any(e => ExplicitHardDeletes.TryGetValue(e.Entity, out _));

            foreach (var entry in deleted)
            {
                var entity = entry.Entity;

                if (ExplicitHardDeletes.TryGetValue(entity, out _))
                {
                    ExplicitHardDeletes.Remove(entity);
                    continue;
                }

                if (_options.HardDeletableTypes.Contains(entity.GetType()) || batchHasExplicitHardDelete)
                    continue;

                entry.State = EntityState.Modified;
                entity.IsDeleted = true;
                entity.DeletedDate ??= DateTime.UtcNow;

                foreach (var property in entry.Properties)
                {
                    property.IsModified = property.Metadata.Name is nameof(BaseEntity.IsDeleted)
                                                                 or nameof(BaseEntity.DeletedDate)
                                                                 or nameof(BaseEntity.DeletedBy);
                }

                _logger.LogWarning("حذف فعلي غير صريح لـ {Entity} #{Id} تحوّل إلى Soft Delete - استخدم SoftDeleteAsync أو HardDelete صراحة",
                    entity.GetType().Name, entity.Id);
            }
        }
    }

    // بيانات بلا قيمة تاريخية (جداول الربط، البيانات المؤقتة) - كل خدمة تسجّل أنواعها
    public sealed class SoftDeleteOptions
    {
        public HashSet<Type> HardDeletableTypes { get; } = new();

        public SoftDeleteOptions Allow<T>() where T : BaseEntity
        {
            HardDeletableTypes.Add(typeof(T));
            return this;
        }
    }
}
