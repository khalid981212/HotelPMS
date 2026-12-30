using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;

namespace BuildingBlocks.Shared.Caching
{
    // بديل RedisCacheService لمرحلة "سيرفر واحد" - نفس العقد (ICacheService) بالضبط، بس بدون أي اعتماد
    // على Redis. لما يوصل المشروع لمرحلة أكثر من سيرفر (Load Balancer)، الرجوع لـ RedisCacheService
    // يصير مجرد تبديل سطر تسجيل واحد بـ DependencyInjection.cs - بقية الكود ما يلمس إطلاقاً.
    public class InMemoryCacheService : ICacheService
    {
        private readonly IMemoryCache _memoryCache;

        // نتتبع المفاتيح بأنفسنا - IMemoryCache ما يدعم "امسح كل مفتاح يبدأ بـ..." أصلاً
        private static readonly ConcurrentDictionary<string, byte> _trackedKeys = new();

        public InMemoryCacheService(IMemoryCache memoryCache)
        {
            _memoryCache = memoryCache;
        }

        public Task<T?> GetAsync<T>(string key)
        {
            _memoryCache.TryGetValue(key, out T? value);
            return Task.FromResult(value);
        }

        public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
        {
            if (value is null)
                return Task.CompletedTask;

            if (expiry.HasValue)
                _memoryCache.Set(key, value, expiry.Value);
            else
                _memoryCache.Set(key, value);

            _trackedKeys[key] = 0;
            return Task.CompletedTask;
        }

        // GetOrCreate محمي من «تدافع الكاش»: عند انتهاء مفتاح تحت ضغط (القائمة مثلاً)
        // يبنيه طلب واحد فقط والبقية تنتظره، بدل أن تضرب مئات الطلبات قاعدة البيانات معاً.
        // والنتيجة الفارغة (null) تُخزَّن أيضاً: «لا إعلان في الشريط» لا يعني استعلاماً مع كل صفحة.
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

        private sealed class NullEntry
        {
            public static readonly NullEntry Instance = new();
        }

        private bool TryGetCached<T>(string key, out T value)
        {
            value = default!;
            if (!_memoryCache.TryGetValue(key, out object? stored)) return false;
            if (stored is NullEntry) return true;
            if (stored is T typed) { value = typed; return true; }
            return false;
        }

        public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiry = null)
        {
            if (TryGetCached(key, out T cached)) return cached;

            var gate = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync();
            try
            {
                // من انتظر: الطلب الأول بنى القيمة أثناء انتظاره
                if (TryGetCached(key, out cached)) return cached;

                var fresh = await factory();
                object stored = fresh is null ? NullEntry.Instance : fresh;
                if (expiry.HasValue) _memoryCache.Set(key, stored, expiry.Value);
                else _memoryCache.Set(key, stored);
                _trackedKeys[key] = 0;
                return fresh;
            }
            finally
            {
                gate.Release();
            }
        }

        public Task RemoveAsync(string key)
        {
            _memoryCache.Remove(key);
            _trackedKeys.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task RemoveByPrefixAsync(string prefix)
        {
            foreach (var key in _trackedKeys.Keys.Where(k => k.StartsWith(prefix)).ToList())
            {
                _memoryCache.Remove(key);
                _trackedKeys.TryRemove(key, out _);
            }

            return Task.CompletedTask;
        }

        public Task<bool> ExistsAsync(string key)
        {
            return Task.FromResult(_memoryCache.TryGetValue(key, out _));
        }
    }
}
