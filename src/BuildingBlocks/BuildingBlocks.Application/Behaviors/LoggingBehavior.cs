using System.Diagnostics;
using BuildingBlocks.Application.Messaging;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Application.Behaviors
{
    // يسجّل كل طلب ومدته، وينبّه على البطيء (أكثر من نصف ثانية)
    public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        private const int SlowMilliseconds = 500;

        private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

        public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
        {
            _logger = logger;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            var name = typeof(TRequest).Name;
            var watch = Stopwatch.StartNew();

            try
            {
                return await next();
            }
            finally
            {
                watch.Stop();

                if (watch.ElapsedMilliseconds > SlowMilliseconds)
                    _logger.LogWarning("طلب بطيء {Request} استغرق {Elapsed} ms", name, watch.ElapsedMilliseconds);
                else
                    _logger.LogDebug("{Request} انتهى في {Elapsed} ms", name, watch.ElapsedMilliseconds);
            }
        }
    }
}
