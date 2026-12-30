using AvailabilityService.Application.Features.Holds.Dtos;
using AvailabilityService.Application.Mapping;
using AvailabilityService.Domain.Entities.Holds;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.IUnitOfWork;

namespace AvailabilityService.Application.Features.Holds.Queries.GetHold
{
    public class GetHoldQueryHandler : IQueryHandler<GetHoldQuery, HoldDto?>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetHoldQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<HoldDto?> Handle(GetHoldQuery request, CancellationToken cancellationToken)
        {
            var hold = await _unitOfWork.Repository<TbHold>().FirstOrDefaultAsync(h => h.Code == request.Code, asNoTracking: true,
                cancellationToken: cancellationToken);
            return hold == null ? null : ClsHoldMapper.ToDto(hold);
        }
    }
}
