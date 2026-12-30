using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Application.Messaging
{
    public sealed class Sender : ISender
    {
        // غلاف لكل نوع طلب يُبنى مرة واحدة (Reflection مرة واحدة فقط لكل نوع، ثم استدعاء مباشر)
        private static readonly ConcurrentDictionary<Type, object> Wrappers = new();

        private readonly IServiceProvider _serviceProvider;

        public Sender(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var wrapper = (RequestHandlerWrapper<TResponse>)Wrappers.GetOrAdd(request.GetType(), requestType =>
                Activator.CreateInstance(typeof(RequestHandlerWrapperImpl<,>).MakeGenericType(requestType, typeof(TResponse)))!);

            return wrapper.Handle(request, _serviceProvider, cancellationToken);
        }
    }

    internal abstract class RequestHandlerWrapper<TResponse>
    {
        public abstract Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider serviceProvider, CancellationToken cancellationToken);
    }

    internal sealed class RequestHandlerWrapperImpl<TRequest, TResponse> : RequestHandlerWrapper<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public override Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider serviceProvider, CancellationToken cancellationToken)
        {
            var typedRequest = (TRequest)request;
            var handler = serviceProvider.GetService<IRequestHandler<TRequest, TResponse>>()
                ?? throw new InvalidOperationException($"لا يوجد Handler مسجّل للطلب {typeof(TRequest).Name}");

            RequestHandlerDelegate<TResponse> pipeline = () => handler.Handle(typedRequest, cancellationToken);

            // نلفّ من الآخر للأول: أول سلوك مسجّل يكون الأبعد (يبدأ أولاً وينتهي أخيراً)
            var behaviors = serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse();
            foreach (var behavior in behaviors)
            {
                var next = pipeline;
                var current = behavior;
                pipeline = () => current.Handle(typedRequest, next, cancellationToken);
            }

            return pipeline();
        }
    }
}
