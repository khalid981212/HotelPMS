using BuildingBlocks.Shared.Caching;

namespace BuildingBlocks.Application.Common
{
    // المنطقة الزمنية للفندق (Asia/Riyadh...) من خدمة الفنادق
    public interface IPropertyTimeZoneProvider
    {
        Task<ExternalResult<string>> GetTimeZoneAsync(int propertyId, CancellationToken cancellationToken);
    }

    // «اليوم» بتوقيت الفندق: المنطقة من خدمة الفنادق (مخزّنة ساعة). إن لم تُعرف قط نستخدم +3 (الخليج وتركيا)
    public sealed class PropertyClock
    {
        private static readonly TimeSpan FreshFor = TimeSpan.FromHours(1);
        private static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan LastKnownFor = TimeSpan.FromDays(7);

        private readonly IPropertyTimeZoneProvider _properties;
        private readonly ICacheService _cache;

        public PropertyClock(IPropertyTimeZoneProvider properties, ICacheService cache)
        {
            _properties = properties;
            _cache = cache;
        }

        public async Task<DateOnly> TodayAsync(int propertyId, CancellationToken cancellationToken)
            => BusinessDate.Today(await TimeZoneAsync(propertyId, cancellationToken));

        public async Task<string?> TimeZoneAsync(int propertyId, CancellationToken cancellationToken)
        {
            var key = $"property:tz:{propertyId}";
            var lastKnownKey = $"property:tz-last:{propertyId}";

            var cached = await _cache.GetAsync<string>(key);
            if (cached != null) return cached.Length == 0 ? null : cached;

            var result = await _properties.GetTimeZoneAsync(propertyId, cancellationToken);
            if (result.IsSuccess && !string.IsNullOrEmpty(result.Data))
            {
                await _cache.SetAsync(key, result.Data, FreshFor);
                await _cache.SetAsync(lastKnownKey, result.Data, LastKnownFor);
                return result.Data;
            }

            // تعذّرت القراءة: آخر منطقة معروفة إن وُجدت، ونعيد المحاولة بعد دقيقة لا بعد ساعة
            var lastKnown = await _cache.GetAsync<string>(lastKnownKey);
            await _cache.SetAsync(key, lastKnown ?? string.Empty, RetryAfter);
            return lastKnown;
        }
    }
}
