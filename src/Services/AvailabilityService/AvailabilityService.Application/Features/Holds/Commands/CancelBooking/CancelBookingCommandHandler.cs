using AvailabilityService.Application.Common;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Holds;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;

namespace AvailabilityService.Application.Features.Holds.Commands.CancelBooking
{
    public class CancelBookingCommandHandler : ICommandHandler<CancelBookingCommand>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InventoryDays _days;

        public CancelBookingCommandHandler(IUnitOfWork unitOfWork, InventoryDays days)
        {
            _unitOfWork = unitOfWork;
            _days = days;
        }

        public async Task<OperationResult> Handle(CancelBookingCommand request, CancellationToken cancellationToken)
        {
            var hold = await _unitOfWork.Repository<TbHold>().FirstOrDefaultAsync(h => h.Code == request.Code, cancellationToken: cancellationToken);
            if (hold == null) return OperationResult.Failure("الحجز غير موجود");
            if (!AvailabilityAccess.CanAccess(request.Scope, hold.PropertyId)) return OperationResult.Failure(AvailabilityAccess.Denied);

            if (hold.Status == HoldStatus.Cancelled)
                return OperationResult.Success("الحجز مُلغى مسبقاً");

            if (hold.Status != HoldStatus.Confirmed)
                return OperationResult.Failure($"لا يمكن الإلغاء - الحالة: {HoldStatus.GetName(hold.Status)}");

            await _days.ReleaseBookedAsync(hold.RoomTypeId, hold.CheckIn, hold.CheckOut, hold.Rooms);

            hold.Status = HoldStatus.Cancelled;
            hold.ReleasedAt = DateTime.UtcNow;
            hold.UpdatedDate = DateTime.UtcNow;
            hold.UpdatedBy = request.Actor.UserId;

            await _unitOfWork.SaveChangesAsync();
            return OperationResult.Success("أُلغي الحجز وعادت الغرف للبيع");
        }
    }
}
