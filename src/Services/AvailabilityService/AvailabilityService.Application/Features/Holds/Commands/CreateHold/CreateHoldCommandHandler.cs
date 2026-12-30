using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Holds.Dtos;
using AvailabilityService.Application.Mapping;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Holds;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;
using BuildingBlocks.Shared.Services;

namespace AvailabilityService.Application.Features.Holds.Commands.CreateHold
{
    public class CreateHoldCommandHandler : ICommandHandler<CreateHoldCommand, OperationResult<HoldDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InventoryDays _days;

        public CreateHoldCommandHandler(IUnitOfWork unitOfWork, InventoryDays days)
        {
            _unitOfWork = unitOfWork;
            _days = days;
        }

        public async Task<OperationResult<HoldDto>> Handle(CreateHoldCommand request, CancellationToken cancellationToken)
        {
            var dto = request.Dto;

            var error = AvailabilityAccess.ValidateStay(dto.CheckIn, dto.CheckOut);
            if (error != null) return OperationResult<HoldDto>.Failure(error);
            if (dto.Rooms > AvailabilityLimits.MaxRoomsPerHold) return OperationResult<HoldDto>.Failure($"أقصى عدد غرف {AvailabilityLimits.MaxRoomsPerHold}");

            var inventory = await _unitOfWork.Repository<TbRoomTypeInventory>().FirstOrDefaultAsync(
                t => t.RoomTypeId == dto.RoomTypeId && t.PropertyId == dto.PropertyId, asNoTracking: true, cancellationToken: cancellationToken);
            if (inventory == null || !inventory.IsBookable)
                return OperationResult<HoldDto>.Failure("نوع الغرفة غير متاح للحجز");

            // 1) سطور الليالي موجودة  2) خصم ذرّي مشروط لكل الليالي معاً
            await _days.EnsureAsync(dto.PropertyId, dto.RoomTypeId, dto.CheckIn, dto.CheckOut);
            if (!await _days.TryHoldAsync(dto.RoomTypeId, dto.CheckIn, dto.CheckOut, dto.Rooms, inventory.SellableRooms))
                return OperationResult<HoldDto>.Failure("لم تعد الغرف متاحة لكل الليالي المطلوبة - اختر تواريخ أو نوعاً آخر");

            var hold = new TbHold
            {
                Code = CodeGenerator.BookingNumber("HLD"),
                PropertyId = dto.PropertyId,
                RoomTypeId = dto.RoomTypeId,
                CheckIn = dto.CheckIn,
                CheckOut = dto.CheckOut,
                Rooms = dto.Rooms,
                ExpiresAt = DateTime.UtcNow.AddMinutes(AvailabilityLimits.HoldMinutes),
                Status = HoldStatus.Active,
                Reference = string.IsNullOrWhiteSpace(dto.Reference) ? null : dto.Reference.Trim()
            };

            await _unitOfWork.Repository<TbHold>().AddAsync(hold, request.Actor.UserId, cancellationToken);
            await _unitOfWork.SaveChangesAsync();

            return OperationResult<HoldDto>.Success(ClsHoldMapper.ToDto(hold), $"الغرف محجوزة مؤقتاً لمدة {AvailabilityLimits.HoldMinutes} دقيقة");
        }
    }
}
