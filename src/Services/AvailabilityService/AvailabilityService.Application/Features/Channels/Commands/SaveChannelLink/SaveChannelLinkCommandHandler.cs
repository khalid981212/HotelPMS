using System.Security.Cryptography;
using AvailabilityService.Application.Common;
using AvailabilityService.Application.Common.External;
using AvailabilityService.Application.Features.Channels.Dtos;
using AvailabilityService.Domain.Constants;
using AvailabilityService.Domain.Entities.Channels;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;

namespace AvailabilityService.Application.Features.Channels.Commands.SaveChannelLink
{
    public class SaveChannelLinkCommandHandler : ICommandHandler<SaveChannelLinkCommand, OperationResult<ChannelSyncResultDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IChannelCalendarFetcher _fetcher;
        private readonly ChannelSynchronizer _sync;

        public SaveChannelLinkCommandHandler(IUnitOfWork unitOfWork, IChannelCalendarFetcher fetcher, ChannelSynchronizer sync)
        {
            _unitOfWork = unitOfWork;
            _fetcher = fetcher;
            _sync = sync;
        }

        public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

        public async Task<OperationResult<ChannelSyncResultDto>> Handle(SaveChannelLinkCommand request, CancellationToken cancellationToken)
        {
            if (!AvailabilityAccess.CanAccess(request.Scope, request.PropertyId))
                return OperationResult<ChannelSyncResultDto>.Failure(AvailabilityAccess.Denied);

            var dto = request.Dto;
            if (!await _unitOfWork.Repository<TbRoomTypeInventory>().ExistsAsync(t => t.RoomTypeId == dto.RoomTypeId && t.PropertyId == request.PropertyId, cancellationToken: cancellationToken))
                return OperationResult<ChannelSyncResultDto>.Failure("نوع الغرفة غير موجود");

            var url = string.IsNullOrWhiteSpace(dto.ImportUrl) ? null : dto.ImportUrl.Trim();
            if (url != null && _fetcher.ValidateUrl(url) is { } urlError)
                return OperationResult<ChannelSyncResultDto>.Failure(urlError);

            var repo = _unitOfWork.Repository<TbChannelLink>();
            TbChannelLink link;
            var oldRoomType = 0;
            if (dto.Id.HasValue)
            {
                var existing = await repo.FirstOrDefaultAsync(l => l.Id == dto.Id.Value && l.PropertyId == request.PropertyId, cancellationToken: cancellationToken);
                if (existing == null) return OperationResult<ChannelSyncResultDto>.Failure("الرابط غير موجود");
                link = existing;
                oldRoomType = link.RoomTypeId;
                link.UpdatedDate = DateTime.UtcNow;
                link.UpdatedBy = request.Actor.UserId;
            }
            else
            {
                if (await repo.CountAsync(l => l.RoomTypeId == dto.RoomTypeId, cancellationToken: cancellationToken) >= ChannelLimits.MaxLinksPerRoomType)
                    return OperationResult<ChannelSyncResultDto>.Failure($"الحد {ChannelLimits.MaxLinksPerRoomType} قنوات لكل نوع غرفة");
                link = new TbChannelLink { PropertyId = request.PropertyId, ExportToken = NewToken() };
                await repo.AddAsync(link, request.Actor.UserId, cancellationToken);
            }

            link.RoomTypeId = dto.RoomTypeId;
            link.Channel = ChannelType.Names.ContainsKey(dto.Channel) ? dto.Channel : ChannelType.Other;
            link.Name = dto.Name.Trim();
            link.ImportUrl = url;
            link.IsActive = dto.IsActive;
            await _unitOfWork.SaveChangesAsync();

            // نُقل لنوع آخر أو أُوقف: حجوزاته القديمة لا تُحسب
            if (oldRoomType != 0 && oldRoomType != link.RoomTypeId) await _sync.RecomputeAsync(oldRoomType);
            if (!link.IsActive)
            {
                await _sync.RecomputeAsync(link.RoomTypeId);
                return OperationResult<ChannelSyncResultDto>.Success(new ChannelSyncResultDto { Ok = true, Message = "حُفظ الرابط (موقوف)" }, "حُفظ الرابط (موقوف)");
            }

            var (ok, message) = await _sync.SyncAsync(link, cancellationToken);
            var result = new ChannelSyncResultDto { Ok = ok, Message = message, Blocks = link.LastBlocks, OverbookedNights = link.OverbookedNights };
            return OperationResult<ChannelSyncResultDto>.Success(result, ok ? $"حُفظ الرابط · {message}" : $"حُفظ الرابط لكن التزامن فشل: {message}");
        }
    }
}
