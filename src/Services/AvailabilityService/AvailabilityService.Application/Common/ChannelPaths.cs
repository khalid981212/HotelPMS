namespace AvailabilityService.Application.Common
{
    public static class ChannelPaths
    {
        // رابط تقويمنا عبر البوابة (القناة تقرأه دورياً)
        public static string Export(string token) => $"/api/v1/availability/ical/{token}.ics";
    }
}
