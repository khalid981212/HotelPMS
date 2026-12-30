using AvailabilityService.Application.Common;
using AvailabilityService.Domain.Entities.Channels;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;

namespace AvailabilityService.Application.Features.Channels.Commands.DeleteChannelLink
{
    public class DeleteChannelLinkCommandHandler : ICommandHandler<DeleteChannelLinkCommand>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ChannelSynchronizer _sync;

        public DeleteChannelLinkCommandHandler(IUnitOfWork unitOfWork, ChannelSynchronizer sync)
        {
            _unitOfWork = unitOfWork;
            _sync = sync;
        }

        public async Task<OperationResult> Handle(DeleteChannelLinkCommand request, CancellationToken cancellationToken)
        {
            if (!AvailabilityAccess.CanAccess(request.Scope, request.PropertyId)) return OperationResult.Failure(AvailabilityAccess.Denied);

            var link = await _unitOfWork.Repository<TbChannelLink>().FirstOrDefaultAsync(l => l.Id == request.Id && l.PropertyId == request.PropertyId, cancellationToken: cancellationToken);
            if (link == null) return OperationResult.Failure("الرابط غير موجود");

            await _unitOfWork.Repository<TbChannelBlock>().HardDeleteWhereAsync(b => b.LinkId == link.Id, cancellationToken);
            await _unitOfWork.Repository<TbChannelLink>().SoftDeleteAsync(link.Id, request.Actor.UserId, cancellationToken);
            await _unitOfWork.SaveChangesAsync();
            await _sync.RecomputeAsync(link.RoomTypeId);

            return OperationResult.Success("حُذف الرابط - حجوزات القناة لم تعد تُحسب");
        }
    }
}
