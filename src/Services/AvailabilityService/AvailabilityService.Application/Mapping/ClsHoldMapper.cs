using AvailabilityService.Application.Features.Holds.Dtos;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Holds;

namespace AvailabilityService.Application.Mapping
{
    public static class ClsHoldMapper
    {
        public static HoldDto ToDto(TbHold h) => new()
        {
            Code = h.Code,
            PropertyId = h.PropertyId,
            RoomTypeId = h.RoomTypeId,
            CheckIn = h.CheckIn,
            CheckOut = h.CheckOut,
            Nights = h.Nights,
            Rooms = h.Rooms,
            ExpiresAt = h.ExpiresAt,
            Status = h.Status,
            StatusName = HoldStatus.GetName(h.Status),
            Reference = h.Reference
        };
    }
}
