using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Channels.Dtos;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Channels;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace AvailabilityService.Application.Features.Channels.Queries.GetChannelLinks
{
    public class GetChannelLinksQueryHandler : IQueryHandler<GetChannelLinksQuery, ChannelsOverviewDto?>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetChannelLinksQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ChannelsOverviewDto?> Handle(GetChannelLinksQuery request, CancellationToken cancellationToken)
        {
            if (!AvailabilityAccess.CanAccess(request.Scope, request.PropertyId)) return null;

            var types = await _unitOfWork.Repository<TbRoomTypeInventory>().Query(asNoTracking: true)
                .Where(t => t.PropertyId == request.PropertyId)
                .OrderBy(t => t.RoomTypeName)
                .Select(t => new ChannelRoomTypeDto { Id = t.RoomTypeId, Name = t.RoomTypeName, SellableRooms = t.SellableRooms })
                .ToListAsync(cancellationToken);
            var names = types.ToDictionary(t => t.Id, t => t.Name);

            var links = await _unitOfWork.Repository<TbChannelLink>().Query(asNoTracking: true)
                .Where(l => l.PropertyId == request.PropertyId)
                .OrderBy(l => l.RoomTypeId).ThenBy(l => l.Id)
                .ToListAsync(cancellationToken);

            return new ChannelsOverviewDto
            {
                RoomTypes = types,
                Channels = ChannelType.Names,
                Links = links.Select(l => new ChannelLinkDto
            {
                Id = l.Id,
                RoomTypeId = l.RoomTypeId,
                RoomTypeName = names.GetValueOrDefault(l.RoomTypeId) ?? $"نوع {l.RoomTypeId}",
                Channel = l.Channel,
                ChannelName = ChannelType.GetName(l.Channel),
                Name = l.Name,
                ImportUrl = l.ImportUrl,
                ExportPath = ChannelPaths.Export(l.ExportToken),
                IsActive = l.IsActive,
                LastSyncAt = l.LastSyncAt,
                LastSyncStatus = l.LastSyncStatus,
                LastError = l.LastError,
                LastBlocks = l.LastBlocks,
                OverbookedNights = l.OverbookedNights,
                    LastExportAt = l.LastExportAt
                }).ToList()
            };
        }
    }
}
