using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Availability.Dtos;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace AvailabilityService.Application.Features.Availability.Queries.GetCalendar
{
    public class GetCalendarQueryHandler : IQueryHandler<GetCalendarQuery, OperationResult<List<CalendarRowDto>>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCalendarQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<OperationResult<List<CalendarRowDto>>> Handle(GetCalendarQuery request, CancellationToken cancellationToken)
        {
            if (!AvailabilityAccess.CanAccess(request.Scope, request.PropertyId))
                return OperationResult<List<CalendarRowDto>>.Failure(AvailabilityAccess.Denied);

            var q = request.Query;
            var span = q.To.DayNumber - q.From.DayNumber + 1;
            if (span < 1) return OperationResult<List<CalendarRowDto>>.Failure("تاريخ النهاية قبل البداية");
            if (span > AvailabilityLimits.MaxCalendarDays) return OperationResult<List<CalendarRowDto>>.Failure($"أقصى نطاق {AvailabilityLimits.MaxCalendarDays} يوماً");

            var typesQuery = _unitOfWork.Repository<TbRoomTypeInventory>().Query(asNoTracking: true)
                .Where(t => t.PropertyId == request.PropertyId);
            if (q.RoomTypeId.HasValue)
                typesQuery = typesQuery.Where(t => t.RoomTypeId == q.RoomTypeId.Value);

            var types = await typesQuery.OrderBy(t => t.RoomTypeName).ToListAsync(cancellationToken);
            var typeIds = types.Select(t => t.RoomTypeId).ToList();
            var toExclusive = q.To.AddDays(1);

            var days = await _unitOfWork.Repository<TbInventoryDay>().Query(asNoTracking: true)
                .Where(d => typeIds.Contains(d.RoomTypeId) && d.Date >= q.From && d.Date < toExclusive)
                .ToListAsync(cancellationToken);

            var rows = types.Select(type =>
            {
                var typeDays = days.Where(d => d.RoomTypeId == type.RoomTypeId).ToDictionary(d => d.Date);
                var row = new CalendarRowDto
                {
                    RoomTypeId = type.RoomTypeId,
                    RoomTypeName = type.RoomTypeName,
                    SellableRooms = type.SellableRooms,
                    IsBookable = type.IsBookable
                };

                for (var date = q.From; date < toExclusive; date = date.AddDays(1))
                {
                    typeDays.TryGetValue(date, out var d);
                    var booked = d?.Booked ?? 0;
                    var held = d?.Held ?? 0;
                    var external = d?.External ?? 0;
                    var stop = d?.StopSell ?? false;
                    var free = type.SellableRooms - booked - held - external;

                    row.Days.Add(new CalendarDayDto
                    {
                        Date = date,
                        Booked = booked,
                        Held = held,
                        External = external,
                        StopSell = stop,
                        Available = stop || !type.IsBookable ? 0 : Math.Max(0, free),
                        Overbooked = free < 0
                    });
                }

                return row;
            }).ToList();

            return OperationResult<List<CalendarRowDto>>.Success(rows);
        }
    }
}
