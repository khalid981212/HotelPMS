namespace BuildingBlocks.Application.Messaging
{
    // الكنترولر يعرف ISender فقط - لا يعرف أي Handler ولا أي Repository
    public interface ISender
    {
        Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
    }
}
