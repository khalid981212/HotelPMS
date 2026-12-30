using System.ComponentModel.DataAnnotations;

namespace AvailabilityService.Application.Features.Holds.Dtos
{
    public class HoldRequestDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "الفندق مطلوب")] public int PropertyId { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "اختر نوع الغرفة")] public int RoomTypeId { get; set; }
        [Display(Name = "تاريخ الدخول")] public DateOnly CheckIn { get; set; }
        [Display(Name = "تاريخ الخروج")] public DateOnly CheckOut { get; set; }
        [Display(Name = "عدد الغرف"), Range(1, 10, ErrorMessage = "عدد الغرف من 1 إلى 10")] public int Rooms { get; set; } = 1;
        [Display(Name = "رقم الحجز"), MaxLength(50)] public string? Reference { get; set; }
    }

    public class HoldDto
    {
        public string Code { get; set; } = null!;
        public int PropertyId { get; set; }
        public int RoomTypeId { get; set; }
        public DateOnly CheckIn { get; set; }
        public DateOnly CheckOut { get; set; }
        public int Nights { get; set; }
        public int Rooms { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string? Reference { get; set; }
    }
}
