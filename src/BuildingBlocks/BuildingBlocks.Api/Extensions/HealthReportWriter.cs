using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace BuildingBlocks.Api.Extensions
{
    // رد /health بصيغة JSON: حالة الخدمة وكل فحص فيها (قاعدة البيانات، RabbitMQ) + الإصدار ومدة التشغيل والذاكرة
    // البوابة تجمعها لصفحة «حالة النظام» في اللوحة · الرمز 200 للسليم والمتراجع و503 للمتوقف كما هو
    public static class HealthReportWriter
    {
        private static readonly DateTime StartedAt = Process.GetCurrentProcess().StartTime.ToUniversalTime();
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public static Task WriteAsync(HttpContext context, HealthReport report)
        {
            var process = Process.GetCurrentProcess();
            var environment = context.RequestServices.GetService(typeof(IHostEnvironment)) as IHostEnvironment;
            var version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0];

            var body = new
            {
                status = report.Status.ToString(),
                service = environment?.ApplicationName,
                environment = environment?.EnvironmentName,
                version,
                startedAt = StartedAt,
                uptimeSeconds = (long)(DateTime.UtcNow - StartedAt).TotalSeconds,
                memoryMb = Math.Round(process.WorkingSet64 / 1024d / 1024d, 1),
                threads = process.Threads.Count,
                durationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 1),
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    durationMs = Math.Round(e.Value.Duration.TotalMilliseconds, 1),
                    description = e.Value.Description ?? e.Value.Exception?.Message
                })
            };

            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Headers.CacheControl = "no-store";
            return context.Response.WriteAsync(JsonSerializer.Serialize(body, Json));
        }
    }
}
