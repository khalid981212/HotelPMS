namespace BuildingBlocks.Application.Common
{
    // نتيجة استدعاء خدمة أخرى عبر HTTP: البيانات أو رسالة خطأ تصلح للعرض
    public sealed class ExternalResult<T>
    {
        public bool IsSuccess { get; init; }
        public T? Data { get; init; }
        public string? Error { get; init; }

        public static ExternalResult<T> Ok(T data) => new() { IsSuccess = true, Data = data };
        public static ExternalResult<T> Fail(string error) => new() { IsSuccess = false, Error = error };
    }
}
