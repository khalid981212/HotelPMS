using System.Data;
using BuildingBlocks.Shared.Logging;
using Microsoft.Data.SqlClient;
using Serilog.Core;
using Serilog.Events;

namespace BuildingBlocks.Api.Logging
{
    // السجل المركزي: كل الخدمات تكتب في قاعدة واحدة (HotelPMS_Logs)، وتقرؤه لوحة المنصة من البوابة
    // يُكتب فقط: التحذيرات والأخطاء + أحداث التدقيق (LogType = Audit) · دفعات كل ثانيتين بلا إبطاء الطلبات
    // تعذّر الكتابة (القاعدة متوقفة) لا يوقف الخدمة: Serilog يعيد المحاولة ثم يُسقط الدفعة
    public sealed class SqlLogSink : IBatchedLogEventSink
    {
        public const string Table = "TbLogs";

        private readonly string _connectionString;
        private readonly string _service;
        private bool _ready;

        public SqlLogSink(string connectionString, string service)
        {
            _connectionString = connectionString;
            _service = service;
        }

        // ما يدخل السجل المركزي
        // رسالة الإطار العامة عن الاستثناء مكررة: معالج الأخطاء المشترك يسجله بنفسه مع المسار
        public static bool Accepts(LogEvent e)
            => (e.Level >= LogEventLevel.Warning || e.Properties.ContainsKey(LogProperties.LogType))
               && !(e.Properties.TryGetValue("SourceContext", out var source) && source.ToString() == "\"Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware\"");

        public async Task EmitBatchAsync(IReadOnlyCollection<LogEvent> batch)
        {
            if (!_ready)
            {
                await EnsureStoreAsync();
                _ready = true;
            }

            var table = new DataTable();
            table.Columns.Add("TimeStamp", typeof(DateTime));
            table.Columns.Add("Level", typeof(string));
            table.Columns.Add("LogType", typeof(string));
            table.Columns.Add("Service", typeof(string));
            table.Columns.Add("Message", typeof(string));
            table.Columns.Add("Exception", typeof(string));
            table.Columns.Add("SourceContext", typeof(string));
            table.Columns.Add("RequestPath", typeof(string));
            table.Columns.Add("TraceId", typeof(string));
            table.Columns.Add("UserId", typeof(string));
            table.Columns.Add("UserName", typeof(string));
            table.Columns.Add("Entity", typeof(string));
            table.Columns.Add("EntityKey", typeof(string));
            table.Columns.Add("Action", typeof(string));
            table.Columns.Add("Changes", typeof(string));

            foreach (var e in batch)
            {
                var type = Text(e, LogProperties.LogType) ?? (e.Level >= LogEventLevel.Error ? LogTypes.Error : LogTypes.Warning);
                table.Rows.Add(
                    e.Timestamp.UtcDateTime,
                    e.Level.ToString(),
                    type,
                    Cut(Text(e, "Service") ?? _service, 64),
                    e.RenderMessage(),
                    e.Exception?.ToString(),
                    Cut(Text(e, "SourceContext"), 256),
                    Cut(Text(e, "RequestPath"), 400),
                    Cut(Text(e, "TraceId") ?? e.TraceId?.ToHexString(), 64),
                    Cut(Text(e, LogProperties.UserId), 450),
                    Cut(Text(e, LogProperties.UserName), 256),
                    Cut(Text(e, LogProperties.Entity), 128),
                    Cut(Text(e, LogProperties.EntityKey), 128),
                    Cut(Text(e, LogProperties.Action), 16),
                    Text(e, LogProperties.Changes));
            }

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var copy = new SqlBulkCopy(connection) { DestinationTableName = Table, BatchSize = 500 };
            foreach (DataColumn c in table.Columns) copy.ColumnMappings.Add(c.ColumnName, c.ColumnName);
            await copy.WriteToServerAsync(table);
        }

        public Task OnEmptyBatchAsync() => Task.CompletedTask;

        // القاعدة والجدول يُنشآن تلقائياً أول مرة (أي خدمة تسبق)
        private async Task EnsureStoreAsync()
        {
            var target = new SqlConnectionStringBuilder(_connectionString);
            var database = target.InitialCatalog;

            var master = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };
            await using (var connection = new SqlConnection(master.ConnectionString))
            {
                await connection.OpenAsync();
                await using var create = new SqlCommand("IF DB_ID(@name) IS NULL EXEC('CREATE DATABASE [' + @name + ']')", connection);
                create.Parameters.AddWithValue("@name", database);
                await create.ExecuteNonQueryAsync();
            }

            await using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                await using var create = new SqlCommand($"""
                    IF OBJECT_ID(N'dbo.{Table}') IS NULL
                    BEGIN
                        CREATE TABLE dbo.{Table} (
                            Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_{Table} PRIMARY KEY,
                            TimeStamp DATETIME2 NOT NULL,
                            Level NVARCHAR(16) NOT NULL,
                            LogType NVARCHAR(16) NOT NULL,
                            Service NVARCHAR(64) NULL,
                            Message NVARCHAR(MAX) NULL,
                            Exception NVARCHAR(MAX) NULL,
                            SourceContext NVARCHAR(256) NULL,
                            RequestPath NVARCHAR(400) NULL,
                            TraceId NVARCHAR(64) NULL,
                            UserId NVARCHAR(450) NULL,
                            UserName NVARCHAR(256) NULL,
                            Entity NVARCHAR(128) NULL,
                            EntityKey NVARCHAR(128) NULL,
                            Action NVARCHAR(16) NULL,
                            Changes NVARCHAR(MAX) NULL
                        );
                        CREATE INDEX IX_{Table}_Type_Time ON dbo.{Table} (LogType, TimeStamp DESC);
                        CREATE INDEX IX_{Table}_Time ON dbo.{Table} (TimeStamp DESC);
                        CREATE INDEX IX_{Table}_Entity ON dbo.{Table} (Entity, EntityKey);
                    END
                    """, connection);
                await create.ExecuteNonQueryAsync();
            }
        }

        private static string? Text(LogEvent e, string name)
            => e.Properties.TryGetValue(name, out var value)
                ? value is ScalarValue { Value: var v } ? v?.ToString() : value.ToString()
                : null;

        private static string? Cut(string? value, int max) => value == null ? null : value.Length > max ? value[..max] : value;
    }
}
