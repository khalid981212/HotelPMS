using System.Globalization;
using System.Text;

namespace AvailabilityService.Application.Common
{
    // iCalendar (RFC 5545) بالقدر الذي تستعمله قنوات الحجز: أحداث يوم كامل (DTSTART;VALUE=DATE)
    // ليلة DTEND لا تُحسب (مثل الخروج) · الأسطر المطويّة تُفك · الأحداث الملغاة تُتجاهل
    public static class ICalendar
    {
        public sealed record Event(string Uid, DateOnly Start, DateOnly End, string? Summary);

        public static List<Event> Parse(string text)
        {
            var events = new List<Event>();
            var lines = Unfold(text);
            Dictionary<string, string>? current = null;

            foreach (var line in lines)
            {
                if (line.Equals("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase)) { current = new(StringComparer.OrdinalIgnoreCase); continue; }
                if (line.Equals("END:VEVENT", StringComparison.OrdinalIgnoreCase))
                {
                    if (current != null && TryBuild(current, out var ev)) events.Add(ev);
                    current = null;
                    continue;
                }
                if (current == null) continue;

                var colon = line.IndexOf(':');
                if (colon <= 0) continue;
                var name = line[..colon];
                var semi = name.IndexOf(';');
                var key = (semi > 0 ? name[..semi] : name).ToUpperInvariant();
                current[key] = line[(colon + 1)..].Trim();
            }
            return events;
        }

        private static bool TryBuild(Dictionary<string, string> e, out Event ev)
        {
            ev = null!;
            if (e.TryGetValue("STATUS", out var status) && status.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase)) return false;
            if (!e.TryGetValue("DTSTART", out var startText) || !TryDate(startText, out var start)) return false;

            DateOnly end;
            if (e.TryGetValue("DTEND", out var endText) && TryDate(endText, out var parsedEnd)) end = parsedEnd;
            else end = start.AddDays(1);                       // حدث يوم واحد بلا DTEND
            if (end <= start) end = start.AddDays(1);

            var uid = e.TryGetValue("UID", out var u) && !string.IsNullOrWhiteSpace(u) ? u : $"{start:yyyyMMdd}-{end:yyyyMMdd}";
            e.TryGetValue("SUMMARY", out var summary);
            ev = new Event(uid.Length > 300 ? uid[..300] : uid, start, end, Unescape(summary));
            return true;
        }

        // 20261220 أو 20261220T140000Z (نأخذ التاريخ فقط)
        private static bool TryDate(string value, out DateOnly date)
            => DateOnly.TryParseExact(value.Length >= 8 ? value[..8] : value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

        private static IEnumerable<string> Unfold(string text)
        {
            var result = new List<string>();
            foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                if ((raw.StartsWith(' ') || raw.StartsWith('\t')) && result.Count > 0)
                    result[^1] += raw[1..];
                else if (raw.Length > 0)
                    result.Add(raw.TrimEnd('\r'));
            }
            return result;
        }

        private static string? Unescape(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var s = value.Replace("\\n", " ").Replace("\\,", ",").Replace("\\;", ";").Replace("\\\\", "\\").Trim();
            return s.Length > 200 ? s[..200] : s;
        }

        private static string Escape(string value) => value.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\n", "\\n");

        // تقويم الليالي غير المتاحة (نطاقات متصلة) لقناة واحدة
        public static string Build(string calendarName, string uidPrefix, IEnumerable<(DateOnly Start, DateOnly End)> ranges)
        {
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            sb.Append("BEGIN:VCALENDAR\r\n");
            sb.Append("VERSION:2.0\r\n");
            sb.Append("PRODID:-//Nuzul//HotelPMS Channel Sync//AR\r\n");
            sb.Append("CALSCALE:GREGORIAN\r\n");
            sb.Append("METHOD:PUBLISH\r\n");
            sb.Append("X-WR-CALNAME:").Append(Escape(calendarName)).Append("\r\n");
            foreach (var (start, end) in ranges)
            {
                sb.Append("BEGIN:VEVENT\r\n");
                sb.Append("UID:").Append(uidPrefix).Append('-').Append(start.ToString("yyyyMMdd", CultureInfo.InvariantCulture)).Append("@nuzul\r\n");
                sb.Append("DTSTAMP:").Append(stamp).Append("\r\n");
                sb.Append("DTSTART;VALUE=DATE:").Append(start.ToString("yyyyMMdd", CultureInfo.InvariantCulture)).Append("\r\n");
                sb.Append("DTEND;VALUE=DATE:").Append(end.ToString("yyyyMMdd", CultureInfo.InvariantCulture)).Append("\r\n");
                sb.Append("SUMMARY:Not available\r\n");
                sb.Append("END:VEVENT\r\n");
            }
            sb.Append("END:VCALENDAR\r\n");
            return sb.ToString();
        }

        // تجميع الليالي المتفرقة في نطاقات متصلة
        public static List<(DateOnly Start, DateOnly End)> Ranges(IEnumerable<DateOnly> nights)
        {
            var ranges = new List<(DateOnly, DateOnly)>();
            DateOnly? start = null, last = null;
            foreach (var night in nights.Distinct().OrderBy(d => d))
            {
                if (start == null) { start = last = night; continue; }
                if (night == last!.Value.AddDays(1)) { last = night; continue; }
                ranges.Add((start.Value, last!.Value.AddDays(1)));
                start = last = night;
            }
            if (start != null) ranges.Add((start.Value, last!.Value.AddDays(1)));
            return ranges;
        }
    }
}
