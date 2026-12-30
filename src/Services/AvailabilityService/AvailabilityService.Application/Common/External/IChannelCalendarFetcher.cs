namespace AvailabilityService.Application.Common.External
{
    // جلب تقويم القناة (التنفيذ في الـ Api: HTTPS فقط وحجب العناوين الداخلية)
    public interface IChannelCalendarFetcher
    {
        Task<(string? Content, string? Error)> FetchAsync(string url, CancellationToken cancellationToken);

        // تحقق مبدئي عند الحفظ (الصيغة والعنوان)
        string? ValidateUrl(string url);
    }
}
