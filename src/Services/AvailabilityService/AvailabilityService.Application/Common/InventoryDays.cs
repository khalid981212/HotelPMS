using BuildingBlocks.Domain.IUnitOfWork;

namespace AvailabilityService.Application.Common
{
    // عمليات المخزون اليومي بـ SQL ذرّي مشروط
    // لا "اقرأ ثم اكتب": الشرط والتعديل في جملة UPDATE واحدة، وSQL Server يقفل السطر أثناءها،
    // فحجزان متزامنان لآخر غرفة: الأول ينجح والثاني يجد الشرط غير محقق (0 سطور) فيُرفض
    public class InventoryDays
    {
        private readonly IUnitOfWork _unitOfWork;

        public InventoryDays(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // إنشاء سطور الليالي الناقصة - آمن مع التزامن (UPDLOCK + HOLDLOCK يمنع إدراجين لنفس الليلة)
        public async Task EnsureAsync(int propertyId, int roomTypeId, DateOnly from, DateOnly toExclusive)
        {
            var now = DateTime.UtcNow;
            for (var date = from; date < toExclusive; date = date.AddDays(1))
            {
                await _unitOfWork.ExecuteSqlAsync($@"
                    INSERT INTO TbInventoryDays (PropertyId, RoomTypeId, [Date], Booked, Held, [External], StopSell, CreatedDate, IsDeleted)
                    SELECT {propertyId}, {roomTypeId}, {date}, 0, 0, 0, 0, {now}, 0
                    WHERE NOT EXISTS (SELECT 1 FROM TbInventoryDays WITH (UPDLOCK, HOLDLOCK)
                                      WHERE RoomTypeId = {roomTypeId} AND [Date] = {date})");
            }
        }

        // حجز مؤقت لكل الليالي أو لا شيء: يرجع true فقط إن تحقق الشرط في كل الليالي
        // (الـ Transaction في TransactionBehavior تلغي ما عُدّل إن رجع false)
        public async Task<bool> TryHoldAsync(int roomTypeId, DateOnly checkIn, DateOnly checkOut, int rooms, int sellableRooms)
        {
            var nights = checkOut.DayNumber - checkIn.DayNumber;
            var now = DateTime.UtcNow;

            var affected = await _unitOfWork.ExecuteSqlAsync($@"
                UPDATE TbInventoryDays
                SET Held = Held + {rooms}, UpdatedDate = {now}
                WHERE RoomTypeId = {roomTypeId} AND [Date] >= {checkIn} AND [Date] < {checkOut}
                  AND IsDeleted = 0 AND StopSell = 0
                  AND Booked + Held + [External] + {rooms} <= {sellableRooms}");

            return affected == nights;
        }

        // نقل من مؤقت إلى مؤكد (عند الدفع / التأكيد)
        public Task<int> ConfirmAsync(int roomTypeId, DateOnly checkIn, DateOnly checkOut, int rooms)
            => AdjustAsync(roomTypeId, checkIn, checkOut, bookedDelta: rooms, heldDelta: -rooms);

        // تحرير حجز مؤقت (إلغاء قبل الدفع / انتهاء المدة)
        public Task<int> ReleaseHeldAsync(int roomTypeId, DateOnly checkIn, DateOnly checkOut, int rooms)
            => AdjustAsync(roomTypeId, checkIn, checkOut, bookedDelta: 0, heldDelta: -rooms);

        // إعادة غرف حجز مؤكد (إلغاء الحجز)
        public Task<int> ReleaseBookedAsync(int roomTypeId, DateOnly checkIn, DateOnly checkOut, int rooms)
            => AdjustAsync(roomTypeId, checkIn, checkOut, bookedDelta: -rooms, heldDelta: 0);

        private async Task<int> AdjustAsync(int roomTypeId, DateOnly checkIn, DateOnly checkOut, int bookedDelta, int heldDelta)
        {
            var now = DateTime.UtcNow;
            return await _unitOfWork.ExecuteSqlAsync($@"
                UPDATE TbInventoryDays
                SET Booked = CASE WHEN Booked + {bookedDelta} < 0 THEN 0 ELSE Booked + {bookedDelta} END,
                    Held = CASE WHEN Held + {heldDelta} < 0 THEN 0 ELSE Held + {heldDelta} END,
                    UpdatedDate = {now}
                WHERE RoomTypeId = {roomTypeId} AND [Date] >= {checkIn} AND [Date] < {checkOut} AND IsDeleted = 0");
        }

        // حجوزات القنوات الأخرى: External لكل ليلة = عدد حجوزات القنوات (روابط نوع الغرفة المفعّلة) التي تغطيها
        // يُعاد حسابه كاملاً لنطاق التزامن - لا زيادة ونقصان (التزامن المكرر لا يضاعف)
        public async Task<int> RecomputeExternalAsync(int roomTypeId, DateOnly from, DateOnly toExclusive)
        {
            var now = DateTime.UtcNow;
            return await _unitOfWork.ExecuteSqlAsync($@"
                UPDATE d
                SET [External] = (SELECT COUNT(*) FROM TbChannelBlocks b
                                INNER JOIN TbChannelLinks l ON l.Id = b.LinkId
                                WHERE l.RoomTypeId = d.RoomTypeId AND l.IsActive = 1 AND l.IsDeleted = 0 AND b.IsDeleted = 0
                                  AND b.StartDate <= d.[Date] AND b.EndDate > d.[Date]),
                    UpdatedDate = {now}
                FROM TbInventoryDays d
                WHERE d.RoomTypeId = {roomTypeId} AND d.[Date] >= {from} AND d.[Date] < {toExclusive} AND d.IsDeleted = 0");
        }

        // إيقاف / فتح البيع لنطاق ليالٍ
        public async Task<int> SetStopSellAsync(int roomTypeId, DateOnly from, DateOnly toExclusive, bool stopSell)
        {
            var now = DateTime.UtcNow;
            return await _unitOfWork.ExecuteSqlAsync($@"
                UPDATE TbInventoryDays
                SET StopSell = {stopSell}, UpdatedDate = {now}
                WHERE RoomTypeId = {roomTypeId} AND [Date] >= {from} AND [Date] < {toExclusive} AND IsDeleted = 0");
        }
    }
}
