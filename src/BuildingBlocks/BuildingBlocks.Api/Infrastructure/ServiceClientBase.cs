using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Application.Common;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Api.Infrastructure
{
    // أساس عملاء الخدمات الأخرى: رمز خدمة لكل طلب (property_id للفندق المعني)،
    // وفكّ الغلاف الموحّد { data, message, errors } إلى ExternalResult
    // الخدمة المتوقفة أو البطيئة = فشل برسالة واضحة، لا استثناء يُسقط الطلب
    // serviceName: اسم الخدمة المستدعية كما يظهر في رمزها
    public abstract class ServiceClientBase
    {
        private readonly HttpClient _http;
        private readonly ServiceTokens _tokens;
        private readonly ILogger _logger;
        private readonly string _serviceName;

        protected ServiceClientBase(HttpClient http, ServiceTokens tokens, ILogger logger, string serviceName)
        {
            _http = http;
            _tokens = tokens;
            _logger = logger;
            _serviceName = serviceName;
        }

        protected async Task<ExternalResult<T>> SendAsync<T>(HttpMethod method, string url, int propertyId, object? body, CancellationToken cancellationToken)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.Create(_serviceName, propertyId));
                if (body != null)
                    request.Content = JsonContent.Create(body, options: JsonOpts.Web);

                using var response = await _http.SendAsync(request, cancellationToken);

                JsonElement root = default;
                try
                {
                    using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
                    root = doc.RootElement.Clone();
                }
                catch (JsonException)
                {
                    // رد غير JSON (خطأ بوابة مثلاً)
                }

                if (response.IsSuccessStatusCode && root.ValueKind == JsonValueKind.Object)
                {
                    var data = root.TryGetProperty("data", out var d) && d.ValueKind != JsonValueKind.Null
                        ? d.Deserialize<T>(JsonOpts.Web)
                        : default;
                    return ExternalResult<T>.Ok(data!);
                }

                var error = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("errors", out var e) && e.ValueKind == JsonValueKind.String
                    ? e.GetString()
                    : null;
                return ExternalResult<T>.Fail(error ?? $"خطأ من الخدمة ({(int)response.StatusCode})");
            }
            // الطلب الأصلي أُلغي (المتصفح أغلق الصفحة) - ليس عطلاً في الخدمة الأخرى
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "تعذّر الاتصال بـ {Url}", url);
                return ExternalResult<T>.Fail("الخدمة غير متاحة الآن - حاول بعد قليل");
            }
        }
    }
}
