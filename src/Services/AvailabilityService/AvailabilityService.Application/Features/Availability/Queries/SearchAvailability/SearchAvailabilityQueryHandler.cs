using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Availability.Dtos;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace AvailabilityService.Application.Features.Availability.Queries.SearchAvailability
{
    public class SearchAvailabilityQueryHandler : IQueryHandler<SearchAvailabilityQuery, OperationResult<List<RoomTypeAvailabilityDto>>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public SearchAvailabilityQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<OperationResult<List<RoomTypeAvailabilityDto>>> Handle(SearchAvailabilityQuery request, CancellationToken cancellationToken)
        {
            var s = request.Search;
            var error = AvailabilityAccess.ValidateStay(s.CheckIn, s.CheckOut);
            if (error != null)
                return OperationResult<List<RoomTypeAvailabilityDto>>.Failure(error);

            var nights = s.CheckOut.DayNumber - s.CheckIn.DayNumber;

            var types = await _unitOfWork.Repository<TbRoomTypeInventory>().Query(asNoTracking: true)
                .Where(t => t.PropertyId == request.PropertyId && t.IsBookable && t.SellableRooms > 0)
                .OrderBy(t => t.RoomTypeName)
                .ToListAsync(cancellationToken);

            if (types.Count == 0)
                return OperationResult<List<RoomTypeAvailabilityDto>>.Success(new List<RoomTypeAvailabilityDto>(), "لا توجد غرف متاحة");

            var typeIds = types.Select(t => t.RoomTypeId).ToList();
            var days = await _unitOfWork.Repository<TbInventoryDay>().Query(asNoTracking: true)
                .Where(d => typeIds.Contains(d.RoomTypeId) && d.Date >= s.CheckIn && d.Date < s.CheckOut)
                .Select(d => new { d.RoomTypeId, d.Date, d.Booked, d.Held, d.External, d.StopSell })
                .ToListAsync(cancellationToken);

            var result = new List<RoomTypeAvailabilityDto>();
            foreach (var type in types)
            {
                var typeDays = days.Where(d => d.RoomTypeId == type.RoomTypeId).ToDictionary(d => d.Date);

                // أقل متاح عبر كل الليالي - الليلة بلا سطر = كل الغرف متاحة
                var available = type.SellableRooms;
                for (var date = s.CheckIn; date < s.CheckOut; date = date.AddDays(1))
                {
                    var night = typeDays.TryGetValue(date, out var d)
                        ? (d.StopSell ? 0 : type.SellableRooms - d.Booked - d.Held - d.External)
                        : type.SellableRooms;
                    available = Math.Min(available, Math.Max(0, night));
                }

                // السعة: البالغون والأطفال موزعون على الغرف المطلوبة
                var fits = s.Adults <= type.MaxAdults * s.Rooms && s.Children <= type.MaxChildren * s.Rooms;

                result.Add(new RoomTypeAvailabilityDto
                {
                    RoomTypeId = type.RoomTypeId,
                    RoomTypeName = type.RoomTypeName,
                    MaxAdults = type.MaxAdults,
                    MaxChildren = type.MaxChildren,
                    Available = available,
                    Nights = nights,
                    FitsOccupancy = fits,
                    CanBook = fits && available >= s.Rooms
                });
            }

            return OperationResult<List<RoomTypeAvailabilityDto>>.Success(
                result.OrderByDescending(r => r.CanBook).ThenBy(r => r.RoomTypeName).ToList(),
                result.Any(r => r.CanBook) ? "تم" : "لا توجد غرف متاحة لهذه التواريخ");
        }
    }
}
