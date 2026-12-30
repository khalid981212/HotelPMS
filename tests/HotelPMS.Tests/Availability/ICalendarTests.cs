using AvailabilityService.Application.Common;

namespace HotelPMS.Tests.Availability
{
    // تقويمات القنوات (Airbnb / Booking): القراءة والكتابة
    public class ICalendarTests
    {
        private const string AirbnbSample =
            "BEGIN:VCALENDAR\r\n" +
            "VERSION:2.0\r\n" +
            "BEGIN:VEVENT\r\n" +
            "DTSTART;VALUE=DATE:20270110\r\n" +
            "DTEND;VALUE=DATE:20270113\r\n" +
            "UID:abc-123@airbnb.com\r\n" +
            "SUMMARY:Reserved\\, Ahmed\r\n" +
            "END:VEVENT\r\n" +
            "BEGIN:VEVENT\r\n" +
            "DTSTART:20270120T140000Z\r\n" +
            "UID:single\r\n" +
            "END:VEVENT\r\n" +
            "BEGIN:VEVENT\r\n" +
            "DTSTART;VALUE=DATE:20270201\r\n" +
            "DTEND;VALUE=DATE:20270203\r\n" +
            "STATUS:CANCELLED\r\n" +
            "UID:gone\r\n" +
            "END:VEVENT\r\n" +
            "END:VCALENDAR\r\n";

        [Fact]
        public void Parse_ReadsAllDayEvents_SkipsCancelled()
        {
            var events = ICalendar.Parse(AirbnbSample);

            Assert.Equal(2, events.Count);
            Assert.Equal(new DateOnly(2027, 1, 10), events[0].Start);
            Assert.Equal(new DateOnly(2027, 1, 13), events[0].End);
            Assert.Equal("Reserved, Ahmed", events[0].Summary);
            Assert.Equal("abc-123@airbnb.com", events[0].Uid);
        }

        [Fact]
        public void Parse_EventWithoutEnd_IsOneNight()
        {
            var single = ICalendar.Parse(AirbnbSample).Single(e => e.Uid == "single");

            Assert.Equal(new DateOnly(2027, 1, 20), single.Start);
            Assert.Equal(new DateOnly(2027, 1, 21), single.End);
        }

        [Fact]
        public void Parse_UnfoldsContinuationLines()
        {
            var text = "BEGIN:VEVENT\nDTSTART;VALUE=DATE:20270301\nDTEND;VALUE=DATE:20270302\nSUMMARY:Long\n  name here\nUID:x\nEND:VEVENT\n";

            Assert.Equal("Long name here", ICalendar.Parse(text).Single().Summary);
        }

        [Fact]
        public void Parse_Garbage_ReturnsEmpty()
        {
            Assert.Empty(ICalendar.Parse("<html>not a calendar</html>"));
            Assert.Empty(ICalendar.Parse("BEGIN:VEVENT\nDTSTART:bad\nEND:VEVENT"));
        }

        [Fact]
        public void Ranges_MergesConsecutiveNights()
        {
            var d = new DateOnly(2027, 1, 1);
            var nights = new[] { d.AddDays(5), d, d.AddDays(1), d.AddDays(2), d.AddDays(1), d.AddDays(6), d.AddDays(9) };

            var ranges = ICalendar.Ranges(nights);

            Assert.Equal(new[] { (d, d.AddDays(3)), (d.AddDays(5), d.AddDays(7)), (d.AddDays(9), d.AddDays(10)) }, ranges);
        }

        [Fact]
        public void Build_ThenParse_RoundTrips()
        {
            var d = new DateOnly(2027, 4, 1);
            var text = ICalendar.Build("غرفة; ديلوكس, 1", "room10", new[] { (d, d.AddDays(2)), (d.AddDays(5), d.AddDays(6)) });

            Assert.Contains("X-WR-CALNAME:غرفة\\; ديلوكس\\, 1", text);
            var events = ICalendar.Parse(text);
            Assert.Equal(2, events.Count);
            Assert.Equal((d, d.AddDays(2)), (events[0].Start, events[0].End));
            Assert.All(events, e => Assert.StartsWith("room10-", e.Uid));
        }
    }
}
