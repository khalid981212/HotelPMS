using AvailabilityService.Application.Common;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Holds;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;

namespace AvailabilityService.Application.Features.Holds.Commands.ReleaseHold
{
    public class ReleaseHoldCommandHandler : ICommandHandler<ReleaseHoldCommand>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InventoryDays _days;

        public ReleaseHoldCommandHandler(IUnitOfWork unitOfWork, InventoryDays days)
        {
            _unitOfWork = unitOfWork;
            _days = days;
        }

        public async Task<OperationResult> Handle(ReleaseHoldCommand request, CancellationToken cancellationToken)
        {
            var hold = await _unitOfWork.Repository<TbHold>().FirstOrDefaultAsync(h => h.Code == request.Code, cancellationToken: cancellationToken);
            if (hold == null) return OperationResult.Failure("الحجز المؤقت غير موجود");

            // تحرير مكرر أو بعد الانتهاء = نجاح بلا تغيير
            if (hold.Status is HoldStatus.Released or HoldStatus.Expired)
                return OperationResult.Success("الحجز المؤقت مُلغى مسبقاً");

            if (hold.Status != HoldStatus.Active)
                return OperationResult.Failure($"لا يمكن الإلغاء - الحالة: {HoldStatus.GetName(hold.Status)}");

            await _days.ReleaseHeldAsync(hold.RoomTypeId, hold.CheckIn, hold.CheckOut, hold.Rooms);

            hold.Status = HoldStatus.Released;
            hold.ReleasedAt = DateTime.UtcNow;
            hold.UpdatedDate = DateTime.UtcNow;
            hold.UpdatedBy = request.Actor.UserId;

            await _unitOfWork.SaveChangesAsync();
            return OperationResult.Success("أُلغي الحجز المؤقت وعادت الغرف للبيع");
        }
    }
}
