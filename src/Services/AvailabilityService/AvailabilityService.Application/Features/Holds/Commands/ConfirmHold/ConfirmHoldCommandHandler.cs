using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Holds.Dtos;
using AvailabilityService.Application.Mapping;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Holds;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;

namespace AvailabilityService.Application.Features.Holds.Commands.ConfirmHold
{
    public class ConfirmHoldCommandHandler : ICommandHandler<ConfirmHoldCommand, OperationResult<HoldDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InventoryDays _days;

        public ConfirmHoldCommandHandler(IUnitOfWork unitOfWork, InventoryDays days)
        {
            _unitOfWork = unitOfWork;
            _days = days;
        }

        public async Task<OperationResult<HoldDto>> Handle(ConfirmHoldCommand request, CancellationToken cancellationToken)
        {
            var hold = await _unitOfWork.Repository<TbHold>().FirstOrDefaultAsync(h => h.Code == request.Code, cancellationToken: cancellationToken);
            if (hold == null) return OperationResult<HoldDto>.Failure("الحجز المؤقت غير موجود");

            // تأكيد مكرر (إعادة إرسال من خدمة الحجوزات) = نجاح بلا تغيير
            if (hold.Status == HoldStatus.Confirmed)
                return OperationResult<HoldDto>.Success(ClsHoldMapper.ToDto(hold), "الحجز مؤكد مسبقاً");

            if (hold.Status != HoldStatus.Active)
                return OperationResult<HoldDto>.Failure($"لا يمكن التأكيد - الحالة: {HoldStatus.GetName(hold.Status)}");

            if (hold.ExpiresAt <= DateTime.UtcNow)
                return OperationResult<HoldDto>.Failure("انتهت مدة الحجز المؤقت - ابدأ الحجز من جديد");

            await _days.ConfirmAsync(hold.RoomTypeId, hold.CheckIn, hold.CheckOut, hold.Rooms);

            hold.Status = HoldStatus.Confirmed;
            hold.ConfirmedAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(request.Reference)) hold.Reference = request.Reference.Trim();
            hold.UpdatedDate = DateTime.UtcNow;
            hold.UpdatedBy = request.Actor.UserId;

            await _unitOfWork.SaveChangesAsync();
            return OperationResult<HoldDto>.Success(ClsHoldMapper.ToDto(hold), "تم تأكيد الحجز");
        }
    }
}
