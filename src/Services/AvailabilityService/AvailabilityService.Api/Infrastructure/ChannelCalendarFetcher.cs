using System.Net;
using System.Net.Sockets;
using AvailabilityService.Application.Common.External;
using AvailabilityService.Domain.Constants;

namespace AvailabilityService.Api.Infrastructure
{
    // جلب تقويم القناة: HTTPS فقط، ولا عناوين داخلية (الشبكة المحلية، localhost) - الرابط يكتبه الفندق
    // في بيئة التطوير يُسمح بـ http و localhost (التجربة الشاملة تستورد تقويم المنصة نفسها)
    public sealed class ChannelCalendarFetcher : IChannelCalendarFetcher
    {
        private readonly HttpClient _http;
        private readonly bool _allowLocal;
        private readonly ILogger<ChannelCalendarFetcher> _logger;

        public ChannelCalendarFetcher(HttpClient http, IHostEnvironment environment, ILogger<ChannelCalendarFetcher> logger)
        {
            _http = http;
            _allowLocal = environment.IsDevelopment();
            _logger = logger;
        }

        public string? ValidateUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return "رابط التقويم غير صحيح";
            if (uri.Scheme != Uri.UriSchemeHttps && !(_allowLocal && uri.Scheme == Uri.UriSchemeHttp)) return "رابط التقويم يجب أن يبدأ بـ https://";
            if (!_allowLocal && (uri.IsLoopback || uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6 && IsPrivate(IPAddress.Parse(uri.Host))))
                return "رابط التقويم يشير إلى عنوان داخلي";
            return null;
        }

        public async Task<(string? Content, string? Error)> FetchAsync(string url, CancellationToken cancellationToken)
        {
            if (ValidateUrl(url) is { } invalid) return (null, invalid);
            var uri = new Uri(url);

            try
            {
                // الاسم قد يُحلّ لعنوان داخلي (DNS)
                if (!_allowLocal)
                {
                    var addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost, cancellationToken);
                    if (addresses.Length == 0 || addresses.Any(IsPrivate)) return (null, "رابط التقويم يشير إلى عنوان داخلي");
                }

                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.UserAgent.ParseAdd("NuzulChannelSync/1.0");
                request.Headers.Accept.ParseAdd("text/calendar");
                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (!response.IsSuccessStatusCode) return (null, $"القناة ردّت {(int)response.StatusCode}");

                if (response.Content.Headers.ContentLength > ChannelLimits.MaxCalendarBytes) return (null, "التقويم أكبر من الحد المسموح");
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var limited = new MemoryStream();
                var buffer = new byte[81920];
                int read;
                while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    limited.Write(buffer, 0, read);
                    if (limited.Length > ChannelLimits.MaxCalendarBytes) return (null, "التقويم أكبر من الحد المسموح");
                }
                return (System.Text.Encoding.UTF8.GetString(limited.ToArray()), null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or SocketException)
            {
                _logger.LogWarning(ex, "تعذّر جلب تقويم القناة {Host}", uri.Host);
                return (null, "تعذّر الوصول إلى رابط التقويم");
            }
        }

        private static bool IsPrivate(IPAddress ip)
        {
            if (IPAddress.IsLoopback(ip)) return true;
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
            if (ip.AddressFamily == AddressFamily.InterNetworkV6)
                return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal || ip.Equals(IPAddress.IPv6Any);
            var b = ip.GetAddressBytes();
            return b[0] == 10 || b[0] == 127 || b[0] == 0
                || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 192 && b[1] == 168)
                || (b[0] == 169 && b[1] == 254)
                || (b[0] == 100 && b[1] >= 64 && b[1] <= 127);
        }
    }
}
