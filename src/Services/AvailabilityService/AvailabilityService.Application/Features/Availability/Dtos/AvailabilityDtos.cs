using System.ComponentModel.DataAnnotations;

namespace AvailabilityService.Application.Features.Availability.Dtos
{
    // بحث الإتاحة (موقع الحجز): المتاح لكل نوع غرفة = أقل متاح عبر كل ليالي الإقامة
    public class AvailabilitySearchDto
    {
        [Display(Name = "تاريخ الدخول")] public DateOnly CheckIn { get; set; }
        [Display(Name = "تاريخ الخروج")] public DateOnly CheckOut { get; set; }
        [Display(Name = "البالغون"), Range(1, 20, ErrorMessage = "عدد البالغين من 1 إلى 20")] public int Adults { get; set; } = 2;
        [Display(Name = "الأطفال"), Range(0, 10, ErrorMessage = "عدد الأطفال من 0 إلى 10")] public int Children { get; set; }
        [Display(Name = "عدد الغرف"), Range(1, 10, ErrorMessage = "عدد الغرف من 1 إلى 10")] public int Rooms { get; set; } = 1;
    }

    public class RoomTypeAvailabilityDto
    {
        public int RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = null!;
        public int MaxAdults { get; set; }
        public int MaxChildren { get; set; }
        public int Available { get; set; }              // أقل متاح عبر الليالي
        public int Nights { get; set; }
        public bool FitsOccupancy { get; set; }         // يتسع للضيوف المطلوبين بعدد الغرف المطلوب
        public bool CanBook { get; set; }               // متاح بالعدد المطلوب ويتسع للضيوف
    }

    // بحث السوق: إتاحة عدة منشآت معاً لنفس الإقامة (نتائج البحث بالتواريخ في موقع الحجز)
    public class MultiAvailabilitySearchDto : AvailabilitySearchDto
    {
        public List<int> PropertyIds { get; set; } = new();
    }

    public class PropertyAvailabilityDto
    {
        public int PropertyId { get; set; }
        public List<int> BookableRoomTypeIds { get; set; } = new();     // متاح بالعدد المطلوب ويتسع للضيوف
        public int MaxAvailable { get; set; }                           // أكثر غرف متاحة في نوع واحد («بقي غرفتان»)
    }

    // تقويم الداشبورد
    public class CalendarQueryDto
    {
        public int? RoomTypeId { get; set; }
        [Display(Name = "من")] public DateOnly From { get; set; }
        [Display(Name = "إلى")] public DateOnly To { get; set; }
    }

    public class CalendarRowDto
    {
        public int RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = null!;
        public int SellableRooms { get; set; }
        public bool IsBookable { get; set; }
        public List<CalendarDayDto> Days { get; set; } = new();
    }

    public class CalendarDayDto
    {
        public DateOnly Date { get; set; }
        public int Booked { get; set; }
        public int Held { get; set; }
        public int External { get; set; }               // حجوزات قنوات أخرى (iCal)
        public int Available { get; set; }
        public bool StopSell { get; set; }
        public bool Overbooked { get; set; }            // المحجوز أكبر من الصالح للبيع (غرف عُطّلت بعد الحجز)
    }

    public class StopSellDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "اختر نوع الغرفة")] public int RoomTypeId { get; set; }
        [Display(Name = "من")] public DateOnly From { get; set; }
        [Display(Name = "إلى (شامل)")] public DateOnly To { get; set; }
        public bool StopSell { get; set; } = true;
    }
}
