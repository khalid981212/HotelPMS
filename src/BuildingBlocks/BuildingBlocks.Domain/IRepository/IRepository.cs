using BuildingBlocks.Domain.Common;
using System.Linq.Expressions;

namespace BuildingBlocks.Domain.IRepository
{
    // كل الاستعلامات تستبعد المحذوف تلقائياً (فلتر عام ApplySoftDeleteFilter في DbContext كل خدمة).
    // includeDeleted = true يتجاوز الفلتر (للاستعادة والتقارير)، وQueryDeleted للمحذوفات فقط (سلة المحذوفات)
    public interface IRepository<T> where T : BaseEntity
    {
        // الاستعلام

        IQueryable<T> Query(bool asNoTracking = false, bool includeDeleted = false);

        // المحذوف فقط - لصفحات "سلة المحذوفات"
        IQueryable<T> QueryDeleted(bool asNoTracking = true);

        Task<T?> GetByIdAsync(int id, bool asNoTracking = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes);

        Task<List<T>> GetAllAsync(bool asNoTracking = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes);

        Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, bool asNoTracking = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes);

        Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, bool asNoTracking = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes);

        Task<List<TResult>> GetListAsync<TResult>(Expression<Func<T, TResult>> selector, Expression<Func<T, bool>>? filter = null,
            Expression<Func<T, object>>? orderBy = null, bool isDescending = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes);

        IQueryable<TResult> GetQueryable<TResult>(Expression<Func<T, TResult>> selector, Expression<Func<T, bool>>? filter = null,
            Expression<Func<T, object>>? orderBy = null, bool isDescending = false, bool includeDeleted = false,
            params Expression<Func<T, object>>[] includes);

        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, bool includeDeleted = false, CancellationToken cancellationToken = default);
        Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, bool includeDeleted = false, CancellationToken cancellationToken = default);

        // الإضافة والتعديل

        Task AddAsync(T entity, string? createdBy = null, CancellationToken cancellationToken = default);
        Task AddRangeAsync(IEnumerable<T> entities, string? createdBy = null, CancellationToken cancellationToken = default);
        void Update(T entity, string? updatedBy = null);

        // الحذف المنطقي والاستعادة (تُحفظ مع SaveChanges)

        Task<bool> SoftDeleteAsync(int id, string? deletedBy = null, CancellationToken cancellationToken = default);

        // للحذف المتسلسل: مع الفندق نستدعي SoftDeleteWhereAsync(r => r.PropertyId == id) على غرفه وصوره
        Task<int> SoftDeleteWhereAsync(Expression<Func<T, bool>> predicate, string? deletedBy = null, CancellationToken cancellationToken = default);

        Task<bool> RestoreAsync(int id, string? updatedBy = null, CancellationToken cancellationToken = default);
        Task<int> RestoreWhereAsync(Expression<Func<T, bool>> predicate, string? updatedBy = null, CancellationToken cancellationToken = default);

        // الحذف الفعلي - صريح فقط

        // كيان محمّل: يُحذف مع SaveChanges (ويُحذف معه تابعوه المحمّلون إن كانت علاقتهم Cascade)
        void HardDelete(T entity);
        void HardDeleteRange(IEnumerable<T> entities);

        // مباشرة في قاعدة البيانات بلا تحميل - يُنفَّذ فوراً (داخل الـ Transaction إن وُجدت)،
        // للبيانات المؤقتة والكبيرة: رموز OTP المنتهية، الإشعارات القديمة، السلال المهجورة
        Task<int> HardDeleteWhereAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    }
}