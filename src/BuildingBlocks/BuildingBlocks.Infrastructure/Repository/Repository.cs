using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.IRepository;
using BuildingBlocks.Infrastructure.Interceptors;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace BuildingBlocks.Infrastructure.Repository
{
    public class Repository<T> : IRepository<T> where T : BaseEntity
    {
        private readonly DbContext _context;
        private readonly DbSet<T> _dbSet;

        public Repository(DbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        // الاستعلام

        public IQueryable<T> Query(bool asNoTracking = false, bool includeDeleted = false)
        {
            IQueryable<T> query = _dbSet;

            // الفلتر العام (!IsDeleted) مفعّل في DbContext كل خدمة (ApplySoftDeleteFilter) لكل BaseEntity - هنا نتجاوزه عند الطلب فقط
            if (includeDeleted)
                query = query.IgnoreQueryFilters();

            if (asNoTracking)
                query = query.AsNoTracking();

            return query;
        }

        public IQueryable<T> QueryDeleted(bool asNoTracking = true)
            => Query(asNoTracking, includeDeleted: true).Where(x => x.IsDeleted);

        private IQueryable<T> BuildQuery(bool asNoTracking, bool includeDeleted, params Expression<Func<T, object>>[] includes)
        {
            var query = Query(asNoTracking, includeDeleted);

            foreach (var include in includes)
                query = query.Include(include);

            return query;
        }

        public Task<T?> GetByIdAsync(int id, bool asNoTracking = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes)
            => BuildQuery(asNoTracking, includeDeleted, includes).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<List<T>> GetAllAsync(bool asNoTracking = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes)
            => BuildQuery(asNoTracking, includeDeleted, includes).ToListAsync(cancellationToken);

        public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, bool asNoTracking = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes)
            => BuildQuery(asNoTracking, includeDeleted, includes).Where(predicate).ToListAsync(cancellationToken);

        public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, bool asNoTracking = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes)
            => BuildQuery(asNoTracking, includeDeleted, includes).FirstOrDefaultAsync(predicate, cancellationToken);

        public Task<List<TResult>> GetListAsync<TResult>(Expression<Func<T, TResult>> selector, Expression<Func<T, bool>>? filter = null,
            Expression<Func<T, object>>? orderBy = null, bool isDescending = false, bool includeDeleted = false,
            CancellationToken cancellationToken = default, params Expression<Func<T, object>>[] includes)
            => GetQueryable(selector, filter, orderBy, isDescending, includeDeleted, includes).ToListAsync(cancellationToken);

        public IQueryable<TResult> GetQueryable<TResult>(Expression<Func<T, TResult>> selector, Expression<Func<T, bool>>? filter = null,
            Expression<Func<T, object>>? orderBy = null, bool isDescending = false, bool includeDeleted = false,
            params Expression<Func<T, object>>[] includes)
        {
            var query = BuildQuery(asNoTracking: true, includeDeleted, includes);

            if (filter != null)
                query = query.Where(filter);

            if (orderBy != null)
                query = isDescending ? query.OrderByDescending(orderBy) : query.OrderBy(orderBy);

            return query.Select(selector);
        }

        public Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, bool includeDeleted = false, CancellationToken cancellationToken = default)
            => Query(asNoTracking: true, includeDeleted).AnyAsync(predicate, cancellationToken);

        public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, bool includeDeleted = false, CancellationToken cancellationToken = default)
        {
            var query = Query(asNoTracking: true, includeDeleted);
            return predicate == null ? query.CountAsync(cancellationToken) : query.CountAsync(predicate, cancellationToken);
        }

        // الإضافة والتعديل

        private static void PrepareEntity(T entity, string? createdBy)
        {
            entity.CreatedDate = DateTime.UtcNow;

            if (!string.IsNullOrEmpty(createdBy))
                entity.CreatedBy = createdBy;

            entity.IsDeleted = false;
            entity.DeletedDate = null;
            entity.DeletedBy = null;
        }

        public async Task AddAsync(T entity, string? createdBy = null, CancellationToken cancellationToken = default)
        {
            PrepareEntity(entity, createdBy);
            await _dbSet.AddAsync(entity, cancellationToken);
        }

        public async Task AddRangeAsync(IEnumerable<T> entities, string? createdBy = null, CancellationToken cancellationToken = default)
        {
            var list = entities as IList<T> ?? entities.ToList();

            foreach (var entity in list)
                PrepareEntity(entity, createdBy);

            await _dbSet.AddRangeAsync(list, cancellationToken);
        }

        public void Update(T entity, string? updatedBy = null)
        {
            entity.UpdatedDate = DateTime.UtcNow;

            if (!string.IsNullOrEmpty(updatedBy))
                entity.UpdatedBy = updatedBy;

            _dbSet.Update(entity);

            var entry = _context.Entry(entity);
            entry.Property(x => x.Id).IsModified = false;
            entry.Property(x => x.CreatedDate).IsModified = false;
            entry.Property(x => x.CreatedBy).IsModified = false;
        }

        // الحذف المنطقي والاستعادة

        private static void MarkDeleted(T entity, string? deletedBy, DateTime now)
        {
            entity.IsDeleted = true;
            entity.DeletedDate = now;
            entity.DeletedBy = deletedBy;
        }

        private static void MarkRestored(T entity, string? updatedBy, DateTime now)
        {
            entity.IsDeleted = false;
            entity.DeletedDate = null;
            entity.DeletedBy = null;
            entity.UpdatedDate = now;

            if (!string.IsNullOrEmpty(updatedBy))
                entity.UpdatedBy = updatedBy;
        }

        public async Task<bool> SoftDeleteAsync(int id, string? deletedBy = null, CancellationToken cancellationToken = default)
        {
            // IgnoreQueryFilters: للتمييز بين "غير موجود" و"محذوف بالفعل" - الفلتر العام يجعلهما null معاً
            var entity = await _dbSet.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

            if (entity == null || entity.IsDeleted)
                return false;

            MarkDeleted(entity, deletedBy, DateTime.UtcNow);
            return true;
        }

        public async Task<int> SoftDeleteWhereAsync(Expression<Func<T, bool>> predicate, string? deletedBy = null,
            CancellationToken cancellationToken = default)
        {
            var entities = await _dbSet.Where(predicate).ToListAsync(cancellationToken);
            var now = DateTime.UtcNow;

            foreach (var entity in entities)
                MarkDeleted(entity, deletedBy, now);

            return entities.Count;
        }

        public async Task<bool> RestoreAsync(int id, string? updatedBy = null, CancellationToken cancellationToken = default)
        {
            // IgnoreQueryFilters ضروري: الفلتر العام يخفي المحذوف، فبدونه لا يُعثر على السجل أبداً
            var entity = await _dbSet.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

            if (entity == null || !entity.IsDeleted)
                return false;

            MarkRestored(entity, updatedBy, DateTime.UtcNow);
            return true;
        }

        public async Task<int> RestoreWhereAsync(Expression<Func<T, bool>> predicate, string? updatedBy = null,
            CancellationToken cancellationToken = default)
        {
            var entities = await _dbSet.IgnoreQueryFilters()
                .Where(x => x.IsDeleted)
                .Where(predicate)
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;

            foreach (var entity in entities)
                MarkRestored(entity, updatedBy, now);

            return entities.Count;
        }

        // الحذف الفعلي - صريح فقط

        public void HardDelete(T entity)
        {
            // تعليم صريح: صمام SoftDeleteInterceptor يسمح بحذف هذا الكيان فعلياً
            SoftDeleteInterceptor.AllowHardDelete(entity);
            _dbSet.Remove(entity);
        }

        public void HardDeleteRange(IEnumerable<T> entities)
        {
            var list = entities as IList<T> ?? entities.ToList();

            foreach (var entity in list)
                SoftDeleteInterceptor.AllowHardDelete(entity);

            _dbSet.RemoveRange(list);
        }

        // ExecuteDelete لا يمر بالـ ChangeTracker ولا بالـ Interceptor - حذف مباشر في قاعدة البيانات
        public Task<int> HardDeleteWhereAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
            => _dbSet.IgnoreQueryFilters().Where(predicate).ExecuteDeleteAsync(cancellationToken);
    }
}