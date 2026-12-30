namespace BuildingBlocks.Infrastructure.Data
{
    // التهيئة عند التشغيل لكل خدمة: المايجريشن + البيانات الأساسية
    public interface IWebInitialization
    {
        Task InitializeAsync();
    }
}
