using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Channels.Commands.SaveChannelLink;
using AvailabilityService.Domain.Entities.Channels;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;

namespace AvailabilityService.Application.Features.Channels.Commands.RegenerateToken
{
    public class RegenerateTokenCommandHandler : ICommandHandler<RegenerateTokenCommand, OperationResult<string>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public RegenerateTokenCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<OperationResult<string>> Handle(RegenerateTokenCommand request, CancellationToken cancellationToken)
        {
            if (!AvailabilityAccess.CanAccess(request.Scope, request.PropertyId)) return OperationResult<string>.Failure(AvailabilityAccess.Denied);

            var link = await _unitOfWork.Repository<TbChannelLink>().FirstOrDefaultAsync(l => l.Id == request.Id && l.PropertyId == request.PropertyId, cancellationToken: cancellationToken);
            if (link == null) return OperationResult<string>.Failure("الرابط غير موجود");

            link.ExportToken = SaveChannelLinkCommandHandler.NewToken();
            link.LastExportAt = null;
            link.UpdatedDate = DateTime.UtcNow;
            link.UpdatedBy = request.Actor.UserId;
            await _unitOfWork.SaveChangesAsync();

            return OperationResult<string>.Success(ChannelPaths.Export(link.ExportToken), "رابط تصدير جديد - حدّثه في القناة، والقديم توقف");
        }
    }
}
