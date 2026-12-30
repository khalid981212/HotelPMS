using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace BuildingBlocks.Api.Logging
{
    public static class LogStore
    {
        public const string Database = "HotelPMS_Logs";

        // ConnectionStrings:Logs إن وُجد، وإلا نفس خادم الخدمة بقاعدة HotelPMS_Logs - فلا إعداد إضافي في كل خدمة
        // Logging:Central = false يوقفه (الاختبارات مثلاً)
        public static string? ConnectionString(IConfiguration configuration)
        {
            if (configuration.GetValue("Logging:Central", true) == false) return null;

            var explicitValue = configuration.GetConnectionString("Logs");
            if (!string.IsNullOrWhiteSpace(explicitValue)) return explicitValue;

            var service = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(service)) return null;

            return new SqlConnectionStringBuilder(service) { InitialCatalog = Database }.ConnectionString;
        }
    }
}
