namespace BuildingBlocks.Application.Messaging
{
    public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();

    // سلوك يلتف حول كل Handler: التسجيل، التحقق، الـ Transaction... يُكتب مرة ويعمل على الكل
    // الترتيب = ترتيب التسجيل في DependencyInjection (الأول هو الأبعد)
    public interface IPipelineBehavior<in TRequest, TResponse> where TRequest : IRequest<TResponse>
    {
        Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
    }
}
