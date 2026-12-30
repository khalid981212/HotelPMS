using AvailabilityService.Application.Common;
using AvailabilityService.Application.Features.Reports.Dtos;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain;
using BuildingBlocks.Domain.IUnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace AvailabilityService.Application.Features.Reports.Queries.GetOccupancy
{
    public class GetOccupancyReportQueryHandler : IQueryHandler<GetOccupancyReportQuery, OperationResult<OccupancyReportDto>>
    {
        private const int MaxDays = 366;
        private readonly IUnitOfWork _unitOfWork;

        public GetOccupancyReportQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<OperationResult<OccupancyReportDto>> Handle(GetOccupancyReportQuery request, CancellationToken cancellationToken)
        {
            var range = request.Range;

            // موظف الفندق يرى فندقه فقط مهما أرسل
            var propertyId = request.Scope ?? range.PropertyId;
            if (request.Scope == 0) return OperationResult<OccupancyReportDto>.Failure(AvailabilityAccess.Denied);

            var span = range.To.DayNumber - range.From.DayNumber + 1;
            if (span < 1) return OperationResult<OccupancyReportDto>.Failure("تاريخ النهاية قبل البداية");
            if (span > MaxDays) return OperationResult<OccupancyReportDto>.Failure($"أقصى نطاق للتقرير {MaxDays} يوماً");

            var typesQuery = _unitOfWork.Repository<TbRoomTypeInventory>().Query(asNoTracking: true).Where(t => t.IsBookable);
            if (propertyId.HasValue) typesQuery = typesQuery.Where(t => t.PropertyId == propertyId.Value);
            var types = await typesQuery
                .Select(t => new { t.PropertyId, t.RoomTypeId, t.RoomTypeName, t.TotalRooms })
                .ToListAsync(cancellationToken);

            var toExclusive = range.To.AddDays(1);
            var daysQuery = _unitOfWork.Repository<TbInventoryDay>().Query(asNoTracking: true)
                .Where(d => d.Date >= range.From && d.Date < toExclusive);
            if (propertyId.HasValue) daysQuery = daysQuery.Where(d => d.PropertyId == propertyId.Value);

            // تجميع في قاعدة البيانات: سطر لكل نوع غرفة وليلة
            var nights = await daysQuery
                .Select(d => new { d.RoomTypeId, d.Date, Sold = d.Booked + d.External, d.External, d.StopSell })
                .ToListAsync(cancellationToken);

            var typeById = types.ToDictionary(t => t.RoomTypeId);
            var dailyCapacity = types.Sum(t => t.TotalRooms);
            var report = new OccupancyReportDto
            {
                From = range.From,
                To = range.To,
                TotalRooms = dailyCapacity,
                Properties = types.Select(t => t.PropertyId).Distinct().Count()
            };

            // الليلة الموقوفة تخرج من السعة (لا يمكن بيعها) ما لم يُبع منها شيء
            int Sold(int sold, int total) => Math.Min(sold, total);

            var byDate = nights.Where(n => typeById.ContainsKey(n.RoomTypeId)).GroupBy(n => n.Date).ToDictionary(g => g.Key, g => g.ToList());
            for (var date = range.From; date < toExclusive; date = date.AddDays(1))
            {
                byDate.TryGetValue(date, out var rows);
                var stopped = rows?.Where(r => r.StopSell && r.Sold == 0).Sum(r => typeById[r.RoomTypeId].TotalRooms) ?? 0;
                var capacity = dailyCapacity - stopped;
                var sold = rows?.Sum(r => Sold(r.Sold, typeById[r.RoomTypeId].TotalRooms)) ?? 0;
                var external = rows?.Sum(r => r.External) ?? 0;

                report.Days.Add(new OccupancyDayDto { Date = date, Capacity = capacity, Sold = sold, External = external, Occupancy = Percent(sold, capacity) });
                report.CapacityNights += capacity;
                report.SoldNights += sold;
                report.ExternalNights += external;
                report.StopSellNights += stopped;
            }
            report.Occupancy = Percent(report.SoldNights, report.CapacityNights);

            var soldByType = nights.Where(n => typeById.ContainsKey(n.RoomTypeId))
                .GroupBy(n => n.RoomTypeId)
                .ToDictionary(g => g.Key, g => g.Sum(n => Sold(n.Sold, typeById[n.RoomTypeId].TotalRooms)));

            if (propertyId.HasValue)
            {
                report.RoomTypes = types.Select(t =>
                {
                    soldByType.TryGetValue(t.RoomTypeId, out var sold);
                    return new OccupancyRoomTypeDto
                    {
                        RoomTypeId = t.RoomTypeId,
                        RoomTypeName = t.RoomTypeName,
                        TotalRooms = t.TotalRooms,
                        SoldNights = sold,
                        Occupancy = Percent(sold, t.TotalRooms * span)
                    };
                }).OrderByDescending(t => t.Occupancy).ToList();
            }
            else
            {
                report.TopProperties = types.GroupBy(t => t.PropertyId).Select(g =>
                {
                    var rooms = g.Sum(t => t.TotalRooms);
                    var sold = g.Sum(t => soldByType.GetValueOrDefault(t.RoomTypeId));
                    return new OccupancyPropertyDto { PropertyId = g.Key, TotalRooms = rooms, SoldNights = sold, Occupancy = Percent(sold, rooms * span) };
                }).OrderByDescending(p => p.Occupancy).ThenByDescending(p => p.SoldNights).ToList();
            }

            return OperationResult<OccupancyReportDto>.Success(report);
        }

        private static decimal Percent(int part, int whole) => whole <= 0 ? 0 : Math.Round(part * 100m / whole, 1);
    }
}
