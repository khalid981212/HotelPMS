using BuildingBlocks.Domain.Common;

namespace AvailabilityService.Domain.Entities.Inventory
{
    // نسخة خدمة الإتاحة من نوع الغرفة - مصدرها خدمة الفنادق عبر حدث RoomTypeInventoryChanged
    // لا تُعدَّل من هنا أبداً: خدمة الفنادق هي صاحبة البيانات
    public class TbRoomTypeInventory : BaseEntity
    {
        public int PropertyId { get; set; }
        public int RoomTypeId { get; set; }                 // نفس الرقم في خدمة الفنادق (فريد)
        public string RoomTypeName { get; set; } = null!;
        public int MaxAdults { get; set; }
        public int MaxChildren { get; set; }
        public int TotalRooms { get; set; }
        public int SellableRooms { get; set; }              // سقف البيع لكل ليلة
        public bool IsBookable { get; set; }
        public DateTime LastEventAt { get; set; }           // الأحداث الأقدم من هذا تُتجاهل
    }
}
