namespace BuildingBlocks.Application.Media
{
    // صور الخدمات (الفنادق والغرف، صور المستخدمين): الطبقة لا تعرف IFormFile - تستقبل Stream + الاسم والنوع
    // التخزين محلي الآن (مجلد media في كل خدمة، عبر البوابة /media/...) ويمكن استبداله بسحابة بنفس الواجهة
    public interface IImageStorage
    {
        // يحفظ الصورة ويرجع مسارها العام النسبي: /media/{folder}/{name}.ext
        Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken cancellationToken);

        // حذف آمن (ملف غير موجود أو مسار خارجي = لا شيء)
        Task DeleteAsync(string? publicPath);
    }

    // الصورة المرفوعة كما تصل من الكنترولر
    public sealed record ImageUpload(Stream Content, string FileName, string ContentType, long Length);

    public static class ImageRules
    {
        public const long MaxBytes = 5 * 1024 * 1024;

        // التحقق من النوع الحقيقي من أول بايتات الملف (لا من الامتداد أو Content-Type فقط)
        public static async Task<(string? Extension, string? Error)> InspectAsync(ImageUpload upload, CancellationToken cancellationToken)
        {
            if (upload.Length <= 0) return (null, "اختر صورة");
            if (upload.Length > MaxBytes) return (null, $"حجم الصورة يتجاوز {MaxBytes / 1024 / 1024} ميجابايت");

            var head = new byte[12];
            var read = 0;
            while (read < head.Length)
            {
                var n = await upload.Content.ReadAsync(head.AsMemory(read), cancellationToken);
                if (n == 0) break;
                read += n;
            }
            if (upload.Content.CanSeek) upload.Content.Position = 0;

            var ext = Detect(head.AsSpan(0, read));
            return ext == null ? (null, "نوع الصورة غير مدعوم (JPG, PNG, WEBP)") : (ext, null);
        }

        private static string? Detect(ReadOnlySpan<byte> b)
        {
            if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
            if (b.Length >= 8 && b[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ".png";
            if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8)) return ".webp";
            return null;
        }
    }
}
