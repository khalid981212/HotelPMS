using AvailabilityService.Application.Common;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Holds;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AvailabilityService.Application.Features.Holds.Commands.ExpireHolds
{
    public class ExpireHoldsCommandHandler : ICommandHandler<ExpireHoldsCommand, OperationResult<int>>
    {
        private const int BatchSize = 100;

        private readonly IUnitOfWork _unitOfWork;
        private readonly InventoryDays _days;
        private readonly ILogger<ExpireHoldsCommandHandler> _logger;

        public ExpireHoldsCommandHandler(IUnitOfWork unitOfWork, InventoryDays days, ILogger<ExpireHoldsCommandHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _days = days;
            _logger = logger;
        }

        public async Task<OperationResult<int>> Handle(ExpireHoldsCommand request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var expired = await _unitOfWork.Repository<TbHold>().Query()
                .Where(h => h.Status == HoldStatus.Active && h.ExpiresAt <= now)
                .OrderBy(h => h.ExpiresAt)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (expired.Count == 0)
                return OperationResult<int>.Success(0);

            foreach (var hold in expired)
            {
                await _days.ReleaseHeldAsync(hold.RoomTypeId, hold.CheckIn, hold.CheckOut, hold.Rooms);
                hold.Status = HoldStatus.Expired;
                hold.ReleasedAt = now;
                hold.UpdatedDate = now;
            }

            await _unitOfWork.SaveChangesAsync();
            _logger.LogInformation("انتهى {Count} حجز مؤقت وعادت غرفه للبيع", expired.Count);

            return OperationResult<int>.Success(expired.Count);
        }
    }
}
