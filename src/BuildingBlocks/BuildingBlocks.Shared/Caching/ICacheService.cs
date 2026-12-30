namespace BuildingBlocks.Shared.Caching
{
    // عقد الكاش — منفصل تماماً عن Redis عشان BL/Service ما يعرفوش إيه التقنية اللي وراه
    public interface ICacheService
    {
        Task<T?> GetAsync<T>(string key);

        Task SetAsync<T>(string key, T value, TimeSpan? expiry = null);

        // يجيب من الكاش، ولو مش موجود بينفّذ factory ويخزّن الناتج تلقائياً
        Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiry = null);

        Task RemoveAsync(string key);

        // مسح كل المفاتيح اللي تبدأ بـ prefix معين (عبر SCAN مش KEYS — آمن مع بيانات كبيرة)
        Task RemoveByPrefixAsync(string prefix);

        Task<bool> ExistsAsync(string key);
    }
}
