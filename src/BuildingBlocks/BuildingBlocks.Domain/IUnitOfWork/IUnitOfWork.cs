using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.IRepository;
using System;

namespace BuildingBlocks.Domain.IUnitOfWork
{
    public interface IUnitOfWork : IAsyncDisposable
    {
        IRepository<T> Repository<T>() where T : BaseEntity;
        IQueryable<T> Query<T>() where T : class;
        Task<int> SaveChangesAsync();
        Task BeginTransactionAsync();
        Task CommitAsync();
        Task RollbackAsync();

        // تنفيذ SQL شرطي ذرّي (Atomic) - يرجع عدد الصفوف المتأثرة. نستخدمه لعمليات "تحقق وخصم بنفس الوقت"
        // (مخزون، حد استخدام كوبون) بدون فجوة زمنية بين القراءة والكتابة تسمح بـ Race Condition تحت الحمل العالي
        Task<int> ExecuteSqlAsync(FormattableString sql);
    }
}