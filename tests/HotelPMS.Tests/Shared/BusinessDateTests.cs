using BuildingBlocks.Application.Common;

namespace HotelPMS.Tests.Shared
{
    // «اليوم» بتوقيت الفندق وحدود اليوم بـ UTC (إقفال اليوم يعتمد عليها)
    public class BusinessDateTests
    {
        [Fact]
        public void StartUtc_Riyadh_IsThreeHoursEarlier()
        {
            var start = BusinessDate.StartUtc(new DateOnly(2026, 12, 16), "Asia/Riyadh");

            Assert.Equal(new DateTime(2026, 12, 15, 21, 0, 0, DateTimeKind.Utc), start);
        }

        [Fact]
        public void StartUtc_Dubai_IsFourHoursEarlier()
        {
            var start = BusinessDate.StartUtc(new DateOnly(2026, 12, 16), "Asia/Dubai");

            Assert.Equal(new DateTime(2026, 12, 15, 20, 0, 0, DateTimeKind.Utc), start);
        }

        [Fact]
        public void StartUtc_UnknownZone_FallsBackToPlusThree()
        {
            var start = BusinessDate.StartUtc(new DateOnly(2026, 12, 16), "Mars/Olympus");

            Assert.Equal(new DateTime(2026, 12, 15, 21, 0, 0, DateTimeKind.Utc), start);
            Assert.Equal(start, BusinessDate.StartUtc(new DateOnly(2026, 12, 16), null));
        }

        [Fact]
        public void ToLocal_CrossesMidnight()
        {
            var utc = new DateTime(2026, 12, 16, 22, 30, 0, DateTimeKind.Utc);

            var local = BusinessDate.ToLocal(utc, "Europe/Istanbul");

            Assert.Equal(new DateTime(2026, 12, 17, 1, 30, 0), local);
        }

        [Fact]
        public void ToLocal_TreatsUnspecifiedAsUtc()
        {
            var fromDatabase = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Unspecified);

            Assert.Equal(13, BusinessDate.ToLocal(fromDatabase, "Asia/Riyadh").Hour);
        }

        [Fact]
        public void StartUtc_And_ToLocal_AreInverse()
        {
            var day = new DateOnly(2027, 3, 1);

            var local = BusinessDate.ToLocal(BusinessDate.StartUtc(day, "Asia/Riyadh"), "Asia/Riyadh");

            Assert.Equal(day.ToDateTime(TimeOnly.MinValue), local);
        }
    }
}
