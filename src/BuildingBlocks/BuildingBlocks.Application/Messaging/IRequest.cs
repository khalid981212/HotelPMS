using BuildingBlocks.Domain;

namespace BuildingBlocks.Application.Messaging
{
    // الوسيط (Mediator) الداخلي - بلا مكتبة خارجية ولا ترخيص
    // Command = يغيّر البيانات (يمر بالـ Transaction)، Query = قراءة فقط (AsNoTracking + كاش)
    public interface IBaseRequest
    {
    }

    public interface IRequest<TResponse> : IBaseRequest
    {
    }

    public interface ICommand<TResponse> : IRequest<TResponse>
    {
    }

    // أغلب الأوامر ترجع OperationResult فقط
    public interface ICommand : ICommand<OperationResult>
    {
    }

    public interface IQuery<TResponse> : IRequest<TResponse>
    {
    }

    // علامة: الأمر يُنفَّذ داخل Transaction واحدة (TransactionBehavior) - للعمليات متعددة الجداول
    public interface ITransactionalCommand
    {
    }
}
