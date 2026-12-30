namespace BuildingBlocks.Messaging
{
    // إعدادات RabbitMQ (قسم RabbitMq في appsettings) - نفس القيم في كل الخدمات عدا ServiceName
    public class RabbitMqOptions
    {
        public string HostName { get; set; } = "localhost";
        public int Port { get; set; } = 5672;
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public string VirtualHost { get; set; } = "/";

        // Exchange واحد من نوع Topic لكل أحداث المنصة، ومفتاح التوجيه = اسم الحدث
        public string Exchange { get; set; } = "hotelpms.events";

        // بادئة طوابير هذه الخدمة: availability.RoomTypeInventoryChanged
        public string ServiceName { get; set; } = string.Empty;

        public int OutboxIntervalSeconds { get; set; } = 2;
        public int OutboxBatchSize { get; set; } = 50;

        // معالجة الحدث: عدد المحاولات والفاصل بينها، وبعدها ينتقل إلى طابور <queue>.failed
        public int MaxDeliveryAttempts { get; set; } = 5;
        public int RetryDelaySeconds { get; set; } = 30;
    }
}
