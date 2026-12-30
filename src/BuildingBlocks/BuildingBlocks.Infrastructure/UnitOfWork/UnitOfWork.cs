using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.IRepository;
using BuildingBlocks.Domain.IUnitOfWork;
using BuildingBlocks.Infrastructure.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BuildingBlocks.Infrastructure.UnitOfWork
{
    // UnitOfWork عام: كل خدمة تسجّله بـ DbContext الخاص بها (قاعدة بيانات مستقلة لكل خدمة)
    // IDisposable إضافة لـ IAsyncDisposable: أي حاوية تُتلف النطاق بشكل متزامن (Hangfire، اختبارات) لا تفشل
    public class UnitOfWork<TContext> : IUnitOfWork, IDisposable where TContext : DbContext
    {
        private readonly TContext _context;
        private readonly Dictionary<Type, object> _repositories = new();
        private IDbContextTransaction? _transaction;

        public UnitOfWork(TContext context)
        {
            _context = context;
        }

        public IRepository<T> Repository<T>() where T : BaseEntity
        {
            var type = typeof(T);

            if (!_repositories.ContainsKey(type))
                _repositories[type] = new Repository<T>(_context);

            return (IRepository<T>)_repositories[type];
        }

        public IQueryable<T> Query<T>() where T : class
            => _context.Set<T>().AsNoTracking();

        public async Task<int> SaveChangesAsync()
            => await _context.SaveChangesAsync();

        public async Task<int> ExecuteSqlAsync(FormattableString sql)
            => await _context.Database.ExecuteSqlInterpolatedAsync(sql);

        public async Task BeginTransactionAsync()
        {
            if (_transaction != null)
                return;

            _transaction = await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitAsync()
        {
            try
            {
                await SaveChangesAsync();

                if (_transaction != null)
                    await _transaction.CommitAsync();
            }
            catch
            {
                await RollbackAsync();
                throw;
            }
            finally
            {
                if (_transaction != null)
                {
                    await _transaction.DisposeAsync();
                    _transaction = null;
                }
            }
        }

        public async Task RollbackAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_transaction != null)
                await _transaction.DisposeAsync();

            await _context.DisposeAsync();
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _transaction = null;
            _context.Dispose();
        }
    }
}
