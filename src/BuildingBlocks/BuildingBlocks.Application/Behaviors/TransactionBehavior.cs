using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;

namespace BuildingBlocks.Application.Behaviors
{
    // الأوامر المعلَّمة بـ ITransactionalCommand تُنفَّذ داخل Transaction واحدة:
    // عند النجاح Commit، وعند فشل OperationResult أو استثناء Rollback
    // باقي الطلبات تمر بلا أي تكلفة
    public sealed class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        private readonly IUnitOfWork _unitOfWork;

        public TransactionBehavior(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (request is not ITransactionalCommand)
                return await next();

            await _unitOfWork.BeginTransactionAsync();

            try
            {
                var response = await next();

                if (response is OperationResult { IsSuccess: false })
                {
                    await _unitOfWork.RollbackAsync();
                    return response;
                }

                await _unitOfWork.CommitAsync();
                return response;
            }
            catch
            {
                await _unitOfWork.RollbackAsync();
                throw;
            }
        }
    }
}
