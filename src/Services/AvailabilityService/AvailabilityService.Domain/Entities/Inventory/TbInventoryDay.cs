using BuildingBlocks.Domain.Common;

namespace AvailabilityService.Domain.Entities.Inventory
{
    // ليلة واحدة لنوع غرفة: المتاح = SellableRooms - Booked - Held - External (و 0 عند StopSell)
    // السطر يُنشأ عند أول حاجة (حجز، إيقاف بيع) - غيابه يعني ليلة فارغة بالكامل
    // التعديل دائماً بـ UPDATE ذرّي مشروط - لا قراءة ثم كتابة (يمنع الحجز المزدوج تحت الضغط)
    public class TbInventoryDay : BaseEntity
    {
        public int PropertyId { get; set; }
        public int RoomTypeId { get; set; }
        public DateOnly Date { get; set; }
        public int Booked { get; set; }                     // حجوزات مؤكدة
        public int Held { get; set; }                       // حجوزات مؤقتة بانتظار الدفع
        public int External { get; set; }                   // حجوزات من قنوات أخرى (تزامن iCal) - تُحسب من جديد بكل تزامن
        public bool StopSell { get; set; }                  // إيقاف البيع لهذه الليلة
    }
}
