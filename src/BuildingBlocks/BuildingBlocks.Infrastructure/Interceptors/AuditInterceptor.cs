using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Json;
using BuildingBlocks.Infrastructure.Messaging;
using BuildingBlocks.Shared.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Infrastructure.Interceptors
{
    // سجل التدقيق: من أضاف أو عدّل أو حذف ماذا ومتى، وما القيم قبل وبعد - في كل الخدمات بلا كود في كل Handler
    // يُلتقط قبل الحفظ (القيم القديمة) ويُكتب بعد نجاحه فقط (المفاتيح الجديدة صارت معروفة)
    // يُكتب حدثاً في السجل (LogType = Audit)، ويصل لقاعدة السجل المركزية مع الأخطاء
    public sealed class AuditInterceptor : SaveChangesInterceptor
    {
        // عمليات الجملة (تقويم الإتاحة لسنة مثلاً): سطر ملخص بدل مئات الأسطر
        private const int MaxDetailedEntries = 40;

        // حقول لا معنى لتتبعها وحدها (ختم التزامن، نبضة الحضور، تواريخ التعديل نفسها)
        private static readonly HashSet<string> NoiseProperties = new(StringComparer.Ordinal)
        {
            "ConcurrencyStamp", "UpdatedDate", "UpdatedBy", "LastSeenDate", "LastSeenPage", "LastLoginDate", "AccessFailedCount", "RowVersion"
        };

        // قيم لا تُكتب في السجل أبداً
        private static readonly string[] SecretFragments = { "Password", "Hash", "Secret", "Token", "SecurityStamp", "ApiKey", "PrivateKey", "Iban" };

        // جداول البنية التحتية (الرسائل ورموز التجديد) ليست بيانات أعمال
        private static readonly HashSet<string> IgnoredEntities = new(StringComparer.Ordinal)
        {
            nameof(OutboxMessage), nameof(InboxMessage), "TbRefreshToken", "IdentityUserToken", "IdentityUserLogin"
        };

        private static readonly ConditionalWeakTable<DbContext, List<Pending>> PendingByContext = new();
        private static readonly JsonSerializerOptions Json = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        private readonly IHttpContextAccessor _http;
        private readonly ILogger<AuditInterceptor> _logger;

        public AuditInterceptor(IHttpContextAccessor http, ILogger<AuditInterceptor> logger)
        {
            _http = http;
            _logger = logger;
        }

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            Capture(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Capture(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            Write(eventData.Context);
            return base.SavedChanges(eventData, result);
        }

        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            Write(eventData.Context);
            return base.SavedChangesAsync(eventData, result, cancellationToken);
        }

        public override void SaveChangesFailed(DbContextErrorEventData eventData)
        {
            if (eventData.Context != null) PendingByContext.Remove(eventData.Context);
            base.SaveChangesFailed(eventData);
        }

        public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
        {
            if (eventData.Context != null) PendingByContext.Remove(eventData.Context);
            return base.SaveChangesFailedAsync(eventData, cancellationToken);
        }

        private sealed record Pending(EntityEntry Entry, string Entity, string Action, Dictionary<string, object?[]> Changes);

        private void Capture(DbContext? context)
        {
            if (context == null) return;

            var pending = new List<Pending>();
            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;
                if (entry.Metadata.IsOwned()) continue;

                var entity = entry.Metadata.ClrType.Name.Split('`')[0];
                if (IgnoredEntities.Contains(entity)) continue;

                var changes = new Dictionary<string, object?[]>();
                foreach (var property in entry.Properties)
                {
                    var name = property.Metadata.Name;
                    if (property.Metadata.IsPrimaryKey() || NoiseProperties.Contains(name)) continue;

                    switch (entry.State)
                    {
                        case EntityState.Added when property.CurrentValue != null:
                            changes[name] = new[] { null, Safe(name, property.CurrentValue) };
                            break;
                        case EntityState.Modified when property.IsModified && !Equals(property.OriginalValue, property.CurrentValue):
                            changes[name] = new[] { Safe(name, property.OriginalValue), Safe(name, property.CurrentValue) };
                            break;
                    }
                }

                // الحذف المؤقت والاستعادة يظهران «حذف» و«استعادة» لا «تعديل»
                var action = entry.State switch
                {
                    EntityState.Added => "Create",
                    EntityState.Deleted => "Delete",
                    _ when changes.TryGetValue("IsDeleted", out var d) && d[1] is true => "Delete",
                    _ when changes.TryGetValue("IsDeleted", out var d) && d[1] is false => "Restore",
                    _ => "Update"
                };

                if (entry.State == EntityState.Modified && changes.Count == 0) continue;
                pending.Add(new Pending(entry, entity, action, changes));
            }

            if (pending.Count > 0) PendingByContext.AddOrUpdate(context, pending);
        }

        private void Write(DbContext? context)
        {
            if (context == null || !PendingByContext.TryGetValue(context, out var pending)) return;
            PendingByContext.Remove(context);

            var user = _http.HttpContext?.User;
            var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue("sub");
            var userName = user?.FindFirstValue(ClaimTypes.Name) ?? (userId == null ? "النظام" : null);

            try
            {
                if (pending.Count > MaxDetailedEntries)
                {
                    // ملخص لكل نوع وعملية
                    foreach (var group in pending.GroupBy(p => (p.Entity, p.Action)))
                        Log(userId, userName, group.Key.Entity, $"{group.Count()} سجل", group.Key.Action, null);
                    return;
                }

                foreach (var p in pending)
                    Log(userId, userName, p.Entity, Key(p.Entry), p.Action, p.Changes.Count == 0 ? null : JsonSerializer.Serialize(p.Changes, Json));
            }
            catch (Exception ex)
            {
                // السجل لا يُفشل عملية نجحت فعلاً
                _logger.LogWarning(ex, "تعذّر تسجيل التدقيق");
            }
        }

        private void Log(string? userId, string? userName, string entity, string key, string action, string? changes)
        {
            using (_logger.BeginScope(new Dictionary<string, object?>
            {
                [LogProperties.LogType] = LogTypes.Audit,
                [LogProperties.UserId] = userId,
                [LogProperties.UserName] = userName,
                [LogProperties.Changes] = changes
            }))
            {
                _logger.LogInformation("{AuditAction} {AuditEntity} #{AuditKey}", action, entity, key);
            }
        }

        private static string Key(EntityEntry entry)
        {
            var key = entry.Metadata.FindPrimaryKey();
            return key == null ? "—" : string.Join(",", key.Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString()));
        }

        private static object? Safe(string name, object? value)
        {
            if (value == null) return null;
            if (SecretFragments.Any(f => name.Contains(f, StringComparison.OrdinalIgnoreCase))) return "•••";
            return value switch
            {
                string s when s.Length > 300 => s[..300] + "…",
                DateTime or DateOnly or TimeOnly or decimal or bool or int or long or double or Guid or string => value,
                Enum e => e.ToString(),
                _ => value.ToString()
            };
        }
    }
}
