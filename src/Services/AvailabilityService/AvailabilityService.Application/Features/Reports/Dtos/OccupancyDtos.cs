using System.ComponentModel.DataAnnotations;

namespace AvailabilityService.Application.Features.Reports.Dtos
{
    public class ReportRangeDto
    {
        // فارغ = كل الفنادق (مدير المنصة فقط)
        public int? PropertyId { get; set; }
        [Display(Name = "من")] public DateOnly From { get; set; }
        [Display(Name = "إلى")] public DateOnly To { get; set; }
    }

    // الإشغال من مخزون الليالي: المحجوز (من الموقع والاستقبال) + القنوات الأخرى مقابل غرف الفندق
    public class OccupancyReportDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public int TotalRooms { get; set; }
        public int Properties { get; set; }
        public int CapacityNights { get; set; }            // غرف × ليالٍ (بعد استبعاد الليالي الموقوفة)
        public int SoldNights { get; set; }                // محجوز + قنوات أخرى
        public int ExternalNights { get; set; }            // منها من القنوات الأخرى (iCal)
        public int StopSellNights { get; set; }
        public decimal Occupancy { get; set; }             // نسبة مئوية
        public List<OccupancyDayDto> Days { get; set; } = new();
        public List<OccupancyRoomTypeDto> RoomTypes { get; set; } = new();
        public List<OccupancyPropertyDto> TopProperties { get; set; } = new();
    }

    public class OccupancyDayDto
    {
        public DateOnly Date { get; set; }
        public int Capacity { get; set; }
        public int Sold { get; set; }
        public int External { get; set; }
        public decimal Occupancy { get; set; }
    }

    public class OccupancyRoomTypeDto
    {
        public int RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = null!;
        public int TotalRooms { get; set; }
        public int SoldNights { get; set; }
        public decimal Occupancy { get; set; }
    }

    public class OccupancyPropertyDto
    {
        public int PropertyId { get; set; }
        public int TotalRooms { get; set; }
        public int SoldNights { get; set; }
        public decimal Occupancy { get; set; }
    }
}
