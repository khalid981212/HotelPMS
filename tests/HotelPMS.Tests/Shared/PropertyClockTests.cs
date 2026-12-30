using BuildingBlocks.Application.Common;
using BuildingBlocks.Shared.Caching;

namespace HotelPMS.Tests.Shared
{
    // المنطقة الزمنية للفندق عند تعذّر خدمة الفنادق: لا يثبت الخطأ ساعة كاملة
    public class PropertyClockTests
    {
        private const int PropertyId = 7;

        private readonly FakeProvider _provider = new();
        private readonly FakeCache _cache = new();
        private readonly PropertyClock _clock;

        public PropertyClockTests()
        {
            _clock = new PropertyClock(_provider, _cache);
        }

        private Task<string?> ZoneAsync() => _clock.TimeZoneAsync(PropertyId, CancellationToken.None);

        [Fact]
        public async Task Success_IsCachedForAnHour()
        {
            _provider.Zone = "Asia/Dubai";

            Assert.Equal("Asia/Dubai", await ZoneAsync());
            _cache.Advance(TimeSpan.FromMinutes(59));
            Assert.Equal("Asia/Dubai", await ZoneAsync());

            Assert.Equal(1, _provider.Calls);
        }

        [Fact]
        public async Task FirstReadFails_RetriesAfterAMinute()
        {
            Assert.Null(await ZoneAsync());
            Assert.Null(await ZoneAsync());
            Assert.Equal(1, _provider.Calls);

            _provider.Zone = "Asia/Dubai";
            _cache.Advance(TimeSpan.FromMinutes(1));

            Assert.Equal("Asia/Dubai", await ZoneAsync());
        }

        [Fact]
        public async Task LaterFailure_KeepsLastKnownZone()
        {
            _provider.Zone = "Asia/Muscat";
            await ZoneAsync();

            _provider.Zone = null;
            _cache.Advance(TimeSpan.FromHours(2));

            Assert.Equal("Asia/Muscat", await ZoneAsync());
            Assert.Equal(2, _provider.Calls);
        }

        private sealed class FakeProvider : IPropertyTimeZoneProvider
        {
            public string? Zone { get; set; }
            public int Calls { get; private set; }

            public Task<ExternalResult<string>> GetTimeZoneAsync(int propertyId, CancellationToken cancellationToken)
            {
                Calls++;
                return Task.FromResult(Zone == null ? ExternalResult<string>.Fail("الخدمة غير متاحة") : ExternalResult<string>.Ok(Zone));
            }
        }

        // كاش بساعة يدوية لتجربة انتهاء المدة بلا انتظار
        private sealed class FakeCache : ICacheService
        {
            private readonly Dictionary<string, (object Value, TimeSpan ExpiresAt)> _items = new();
            private TimeSpan _now = TimeSpan.Zero;

            public void Advance(TimeSpan by) => _now += by;

            public Task<T?> GetAsync<T>(string key)
                => Task.FromResult(_items.TryGetValue(key, out var item) && item.ExpiresAt > _now ? (T?)item.Value : default);

            public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
            {
                _items[key] = (value!, expiry.HasValue ? _now + expiry.Value : TimeSpan.MaxValue);
                return Task.CompletedTask;
            }

            public Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiry = null) => throw new NotSupportedException();
            public Task RemoveAsync(string key) => throw new NotSupportedException();
            public Task RemoveByPrefixAsync(string prefix) => throw new NotSupportedException();
            public Task<bool> ExistsAsync(string key) => throw new NotSupportedException();
        }
    }
}
