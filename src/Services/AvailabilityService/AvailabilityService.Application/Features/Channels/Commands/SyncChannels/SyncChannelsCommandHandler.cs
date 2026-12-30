using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Channels.Dtos;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Channels;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AvailabilityService.Application.Features.Channels.Commands.SyncChannels
{
    public class SyncChannelsCommandHandler : ICommandHandler<SyncChannelCommand, OperationResult<ChannelSyncResultDto>>, ICommandHandler<SyncDueChannelsCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ChannelSynchronizer _sync;
        private readonly ILogger<SyncChannelsCommandHandler> _logger;

        public SyncChannelsCommandHandler(IUnitOfWork unitOfWork, ChannelSynchronizer sync, ILogger<SyncChannelsCommandHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _sync = sync;
            _logger = logger;
        }

        public async Task<OperationResult<ChannelSyncResultDto>> Handle(SyncChannelCommand request, CancellationToken cancellationToken)
        {
            if (!AvailabilityAccess.CanAccess(request.Scope, request.PropertyId))
                return OperationResult<ChannelSyncResultDto>.Failure(AvailabilityAccess.Denied);

            var link = await _unitOfWork.Repository<TbChannelLink>().FirstOrDefaultAsync(l => l.Id == request.Id && l.PropertyId == request.PropertyId, cancellationToken: cancellationToken);
            if (link == null) return OperationResult<ChannelSyncResultDto>.Failure("الرابط غير موجود");
            if (!link.IsActive) return OperationResult<ChannelSyncResultDto>.Failure("الرابط موقوف - فعّله أولاً");

            var (ok, message) = await _sync.SyncAsync(link, cancellationToken);
            var result = new ChannelSyncResultDto { Ok = ok, Message = message, Blocks = link.LastBlocks, OverbookedNights = link.OverbookedNights };
            return ok ? OperationResult<ChannelSyncResultDto>.Success(result, message) : OperationResult<ChannelSyncResultDto>.Failure(message);
        }

        public async Task<int> Handle(SyncDueChannelsCommand request, CancellationToken cancellationToken)
        {
            var due = DateTime.UtcNow - ChannelLimits.SyncInterval;
            var links = await _unitOfWork.Repository<TbChannelLink>().Query()
                .Where(l => l.IsActive && l.ImportUrl != null && (l.LastSyncAt == null || l.LastSyncAt < due))
                .OrderBy(l => l.LastSyncAt)
                .Take(request.Batch)
                .ToListAsync(cancellationToken);

            foreach (var link in links)
            {
                try
                {
                    await _sync.SyncAsync(link, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "تزامن القناة {LinkId} فشل", link.Id);
                }
            }
            return links.Count;
        }
    }
}
