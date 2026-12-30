using AvailabilityService.Application.Common;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.Extensions.Logging;

namespace AvailabilityService.Application.Features.Availability.Commands.SetStopSell
{
    public class SetStopSellCommandHandler : ICommandHandler<SetStopSellCommand>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly InventoryDays _days;
        private readonly ILogger<SetStopSellCommandHandler> _logger;

        public SetStopSellCommandHandler(IUnitOfWork unitOfWork, InventoryDays days, ILogger<SetStopSellCommandHandler> logger)
        {
            _unitOfWork = unitOfWork;
            _days = days;
            _logger = logger;
        }

        public async Task<OperationResult> Handle(SetStopSellCommand request, CancellationToken cancellationToken)
        {
            if (!AvailabilityAccess.CanAccess(request.Scope, request.PropertyId))
                return OperationResult.Failure(AvailabilityAccess.Denied);

            var dto = request.Dto;
            var toExclusive = dto.To.AddDays(1);
            var span = toExclusive.DayNumber - dto.From.DayNumber;
            if (span < 1) return OperationResult.Failure("تاريخ النهاية قبل البداية");
            if (span > AvailabilityLimits.MaxCalendarDays) return OperationResult.Failure($"أقصى نطاق {AvailabilityLimits.MaxCalendarDays} يوماً");

            if (!await _unitOfWork.Repository<TbRoomTypeInventory>().ExistsAsync(
                    t => t.RoomTypeId == dto.RoomTypeId && t.PropertyId == request.PropertyId, cancellationToken: cancellationToken))
                return OperationResult.Failure("نوع الغرفة غير موجود في هذا الفندق");

            await _days.EnsureAsync(request.PropertyId, dto.RoomTypeId, dto.From, toExclusive);
            await _days.SetStopSellAsync(dto.RoomTypeId, dto.From, toExclusive, dto.StopSell);

            _logger.LogInformation("{Actor}: {Action} البيع لنوع الغرفة {RoomTypeId} من {From} إلى {To}",
                request.Actor.UserName, dto.StopSell ? "أوقف" : "فتح", dto.RoomTypeId, dto.From, dto.To);

            return OperationResult.Success(dto.StopSell ? $"أُوقف البيع {span} ليلة" : $"فُتح البيع {span} ليلة");
        }
    }
}
