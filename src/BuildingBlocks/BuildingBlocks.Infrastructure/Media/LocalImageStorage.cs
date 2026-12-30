using BuildingBlocks.Application.Media;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Infrastructure.Media
{
    // تخزين محلي: {Root}/{folder}/{guid}.ext ويُخدم من الخدمة على /media/... (والبوابة تمرّره)
    // الأسماء عشوائية وفريدة، فتُخزَّن في المتصفح طويلاً بلا خطر صورة قديمة
    public sealed class LocalImageStorage : IImageStorage
    {
        public const string PublicPrefix = "/media";

        private readonly MediaStorageOptions _options;
        private readonly ILogger<LocalImageStorage> _logger;

        public LocalImageStorage(MediaStorageOptions options, ILogger<LocalImageStorage> logger)
        {
            _options = options;
            _logger = logger;
        }

        public async Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken cancellationToken)
        {
            var directory = Path.Combine(_options.RootPath, folder);
            Directory.CreateDirectory(directory);

            var name = $"{Guid.NewGuid():N}{extension}";
            var path = Path.Combine(directory, name);

            await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await content.CopyToAsync(file, cancellationToken);
            }

            return $"{PublicPrefix}/{folder}/{name}";
        }

        public Task DeleteAsync(string? publicPath)
        {
            if (string.IsNullOrWhiteSpace(publicPath) || !publicPath.StartsWith(PublicPrefix + "/", StringComparison.Ordinal))
                return Task.CompletedTask;

            try
            {
                // المسار من قاعدة البيانات لكن نتأكد أنه داخل المجلد (لا ../)
                var relative = publicPath[(PublicPrefix.Length + 1)..].Replace('/', Path.DirectorySeparatorChar);
                var full = Path.GetFullPath(Path.Combine(_options.RootPath, relative));
                var root = Path.GetFullPath(_options.RootPath) + Path.DirectorySeparatorChar;
                if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(full))
                    File.Delete(full);
            }
            catch (Exception ex)
            {
                // ملف يتيم لا يؤثر على عمل النظام
                _logger.LogWarning(ex, "تعذّر حذف الصورة القديمة {Path}", publicPath);
            }

            return Task.CompletedTask;
        }
    }

    public sealed record MediaStorageOptions(string RootPath);

    public static class MediaStorageRegistration
    {
        // rootPath مطلق - يحدده Program من ContentRoot (أو Media:RootPath)
        public static IServiceCollection AddLocalImageStorage(this IServiceCollection services, string rootPath)
        {
            Directory.CreateDirectory(rootPath);
            services.AddSingleton(new MediaStorageOptions(rootPath));
            services.AddSingleton<IImageStorage, LocalImageStorage>();
            return services;
        }
    }
}
