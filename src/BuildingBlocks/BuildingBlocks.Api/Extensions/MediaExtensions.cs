using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace BuildingBlocks.Api.Extensions
{
    // مجلد الصور في الخدمة التي تحفظها: media بجانبها (أو Media:RootPath)، ويُخدم على /media عبر البوابة
    public static class MediaExtensions
    {
        public static string MediaRoot(this WebApplicationBuilder builder)
            => builder.Configuration["Media:RootPath"] is { Length: > 0 } configured
                ? Path.GetFullPath(configured, builder.Environment.ContentRootPath)
                : Path.Combine(builder.Environment.ContentRootPath, "media");

        // أسماء الصور فريدة ولا تتغير، لذا التخزين طويل في المتصفح
        public static WebApplication UseMediaFiles(this WebApplication app, string mediaRoot)
        {
            Directory.CreateDirectory(mediaRoot);
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(mediaRoot),
                RequestPath = "/media",
                OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "public,max-age=2592000,immutable"
            });
            return app;
        }
    }
}
