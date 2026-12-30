using AvailabilityService.Application.Common;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.IntegrationEvents;
using BuildingBlocks.Domain.IUnitOfWork;
using BuildingBlocks.Shared.Caching;
using Microsoft.Extensions.Logging;

namespace AvailabilityService.Application.Features.Inventory.EventHandlers
{
    // نسخة محلية من نوع الغرفة: إضافة أو تحديث - الحدث يحمل الحالة الكاملة فتكراره آمن
    // حدث أقدم من آخر حدث طُبّق (وصل متأخراً) يُتجاهل
    public class RoomTypeInventoryChangedHandler : IIntegrationEventHandler<RoomTypeInventoryChanged>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICacheService _cache;
        private readonly ILogger<RoomTypeInventoryChangedHandler> _logger;

        public RoomTypeInventoryChangedHandler(IUnitOfWork unitOfWork, ICacheService cache, ILogger<RoomTypeInventoryChangedHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _cache = cache;
            _logger = logger;
        }

        public async Task HandleAsync(RoomTypeInventoryChanged @event, CancellationToken cancellationToken)
        {
            var repo = _unitOfWork.Repository<TbRoomTypeInventory>();
            var inventory = await repo.FirstOrDefaultAsync(x => x.RoomTypeId == @event.RoomTypeId, includeDeleted: true,
                cancellationToken: cancellationToken);

            if (inventory == null)
            {
                inventory = new TbRoomTypeInventory { RoomTypeId = @event.RoomTypeId };
                await repo.AddAsync(inventory, "property-service", cancellationToken);
            }
            else if (@event.OccurredAt < inventory.LastEventAt)
            {
                _logger.LogDebug("تجاهل حدث قديم لنوع الغرفة {RoomTypeId}", @event.RoomTypeId);
                return;
            }
            else
            {
                inventory.UpdatedDate = DateTime.UtcNow;
            }

            inventory.PropertyId = @event.PropertyId;
            inventory.RoomTypeName = @event.RoomTypeName;
            inventory.MaxAdults = @event.MaxAdults;
            inventory.MaxChildren = @event.MaxChildren;
            inventory.TotalRooms = @event.TotalRooms;
            inventory.SellableRooms = @event.SellableRooms;
            inventory.IsBookable = @event.IsBookable;
            inventory.LastEventAt = @event.OccurredAt;

            await _unitOfWork.SaveChangesAsync();
            await _cache.RemoveByPrefixAsync(AvailabilityCache.Prefix);

            _logger.LogInformation("مخزون {RoomType} (#{RoomTypeId}) للفندق {PropertyId}: {Sellable}/{Total} غرفة، قابل للحجز: {Bookable}",
                @event.RoomTypeName, @event.RoomTypeId, @event.PropertyId, @event.SellableRooms, @event.TotalRooms, @event.IsBookable);
        }
    }
}
