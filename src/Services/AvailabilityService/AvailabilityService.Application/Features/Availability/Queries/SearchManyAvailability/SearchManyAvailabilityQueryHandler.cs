using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Availability.Dtos;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace AvailabilityService.Application.Features.Availability.Queries.SearchManyAvailability
{
    public class SearchManyAvailabilityQueryHandler : IQueryHandler<SearchManyAvailabilityQuery, OperationResult<List<PropertyAvailabilityDto>>>
    {
        public const int MaxProperties = 100;

        private readonly IUnitOfWork _unitOfWork;

        public SearchManyAvailabilityQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<OperationResult<List<PropertyAvailabilityDto>>> Handle(SearchManyAvailabilityQuery request, CancellationToken cancellationToken)
        {
            var s = request.Search;
            var error = AvailabilityAccess.ValidateStay(s.CheckIn, s.CheckOut);
            if (error != null)
                return OperationResult<List<PropertyAvailabilityDto>>.Failure(error);

            var propertyIds = s.PropertyIds.Where(id => id > 0).Distinct().Take(MaxProperties).ToList();
            if (propertyIds.Count == 0)
                return OperationResult<List<PropertyAvailabilityDto>>.Success(new List<PropertyAvailabilityDto>());

            // الأنواع التي تتسع للضيوف فقط (السعة لا تحتاج أيام المخزون)
            var types = await _unitOfWork.Repository<TbRoomTypeInventory>().Query(asNoTracking: true)
                .Where(t => propertyIds.Contains(t.PropertyId) && t.IsBookable && t.SellableRooms >= s.Rooms
                    && t.MaxAdults * s.Rooms >= s.Adults && t.MaxChildren * s.Rooms >= s.Children)
                .Select(t => new { t.PropertyId, t.RoomTypeId, t.SellableRooms })
                .ToListAsync(cancellationToken);

            if (types.Count == 0)
                return OperationResult<List<PropertyAvailabilityDto>>.Success(new List<PropertyAvailabilityDto>(), "لا توجد غرف متاحة");

            var typeIds = types.Select(t => t.RoomTypeId).ToList();
            var days = await _unitOfWork.Repository<TbInventoryDay>().Query(asNoTracking: true)
                .Where(d => typeIds.Contains(d.RoomTypeId) && d.Date >= s.CheckIn && d.Date < s.CheckOut)
                .Select(d => new { d.RoomTypeId, d.Date, d.Booked, d.Held, d.External, d.StopSell })
                .ToListAsync(cancellationToken);
            var byType = days.GroupBy(d => d.RoomTypeId).ToDictionary(g => g.Key, g => g.ToDictionary(d => d.Date));

            var result = new List<PropertyAvailabilityDto>();
            foreach (var property in types.GroupBy(t => t.PropertyId))
            {
                var item = new PropertyAvailabilityDto { PropertyId = property.Key };
                foreach (var type in property)
                {
                    // أقل متاح عبر الليالي - الليلة بلا سطر = كل الغرف متاحة
                    var available = type.SellableRooms;
                    byType.TryGetValue(type.RoomTypeId, out var typeDays);
                    for (var date = s.CheckIn; date < s.CheckOut && available > 0; date = date.AddDays(1))
                    {
                        if (typeDays == null || !typeDays.TryGetValue(date, out var d)) continue;
                        available = Math.Min(available, Math.Max(0, d.StopSell ? 0 : type.SellableRooms - d.Booked - d.Held - d.External));
                    }

                    if (available < s.Rooms) continue;
                    item.BookableRoomTypeIds.Add(type.RoomTypeId);
                    item.MaxAvailable = Math.Max(item.MaxAvailable, available);
                }

                if (item.BookableRoomTypeIds.Count > 0)
                    result.Add(item);
            }

            return OperationResult<List<PropertyAvailabilityDto>>.Success(result, result.Count == 0 ? "لا توجد غرف متاحة لهذه التواريخ" : "تم");
        }
    }
}
