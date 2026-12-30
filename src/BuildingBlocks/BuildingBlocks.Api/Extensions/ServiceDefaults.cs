using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using BuildingBlocks.Api.Infrastructure;
using BuildingBlocks.Api.Logging;
using BuildingBlocks.Application.Common;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Shared.Responses;
using BuildingBlocks.Shared.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Configuration;

namespace BuildingBlocks.Api.Extensions
{
    // الإعدادات المشتركة لكل خدمة: Serilog · JWT · الغلاف الموحّد · الأخطاء · CORS · حد المحاولات · Health
    // كل خدمة تستدعي AddServiceDefaults ثم UseServiceDefaults فقط - لا تكرار في Program.cs
    public static class ServiceDefaults
    {
        public static WebApplicationBuilder AddServiceDefaults(this WebApplicationBuilder builder)
        {
            builder.Host.UseSerilog((context, config) =>
            {
                config
                    .ReadFrom.Configuration(context.Configuration)
                    .Enrich.WithProperty("Service", context.HostingEnvironment.ApplicationName)
                    .WriteTo.Console(outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{Service}] {Message:lj} | {SourceContext}{NewLine}{Exception}");

                // السجل المركزي (الأخطاء + التدقيق) في قاعدة HotelPMS_Logs - تقرؤه لوحة المنصة
                var logs = LogStore.ConnectionString(context.Configuration);
                if (logs != null)
                {
                    config.WriteTo.Logger(central => central
                        .Filter.ByIncludingOnly(SqlLogSink.Accepts)
                        .WriteTo.Sink(new SqlLogSink(logs, context.HostingEnvironment.ApplicationName),
                            new BatchingOptions { BatchSizeLimit = 200, BufferingTimeLimit = TimeSpan.FromSeconds(2), QueueLimit = 10_000 }));
                }
            });

            var services = builder.Services;

            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUser, CurrentUser>();

            // JWT (التحقق فقط)
            services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
            var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = JwtOptions.SigningKey(jwt),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromMinutes(1),
                        NameClaimType = ClaimTypes.Name,
                        RoleClaimType = ClaimTypes.Role
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnChallenge = async context =>
                        {
                            context.HandleResponse();
                            await WriteAsync(context.Response, 401, "سجّل الدخول أولاً");
                        },
                        OnForbidden = async context =>
                        {
                            await WriteAsync(context.Response, 403, "لا تملك صلاحية لهذا الطلب");
                        }
                    };
                });
            services.AddAuthorization();

            // MVC + الغلاف
            services.AddControllers()
                .AddJsonOptions(o => o.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never);
            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var first = context.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
                                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "البيانات المرسلة غير صحيحة";
                    // رسائل الإطار الإنجليزية (جسم فارغ، JSON تالف، نوع خاطئ) لا تصل للمستخدم كما هي
                    if (!first.Any(c => c is >= '\u0600' and <= '\u06FF'))
                        first = "البيانات المرسلة غير صحيحة";
                    // fields: خطأ كل حقل ليعرضه الجافاسكربت والتطبيق تحت حقله
                    return new BadRequestObjectResult(new ApiResponse { Errors = first, StatusCode = "400", Data = new { fields = FieldErrors(context.ModelState) } });
                };
            });

            services.AddOpenApi("v1");
            services.AddHealthChecks();

            // CORS: الواجهات (MVC / Flutter Web / React) تمر عادةً عبر البوابة - هنا للاحتياط
            var origins = builder.Configuration.GetSection("App:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
            services.AddCors(o => o.AddDefaultPolicy(p =>
            {
                if (origins.Length > 0) p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
            }));

            // حد المحاولات: سياسة "auth" للدخول والتسجيل، و"public" للبحث العام
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = 429;
                // الخدمات الداخلية (رمز خدمة) تتصل من نفس العنوان بكثرة، لذا بلا حد
                options.AddPolicy("auth", context => context.User.IsInRole(RoleType.ServiceRole)
                    ? RateLimitPartition.GetNoLimiter("service")
                    : RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "anon",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
                options.AddPolicy("public", context => context.User.IsInRole(RoleType.ServiceRole)
                    ? RateLimitPartition.GetNoLimiter("service")
                    : RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "anon",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
                options.OnRejected = async (context, _) =>
                {
                    await WriteAsync(context.HttpContext.Response, 429, "محاولات كثيرة - انتظر دقيقة");
                };
            });

            return builder;
        }

        public static WebApplication UseServiceDefaults(this WebApplication app)
        {
            // عنوان المستخدم الحقيقي خلف البوابة (X-Forwarded-For): حد المحاولات لكل مستخدم لا للبوابة كلها
            // الموثوق افتراضياً: البروكسي المحلي (Loopback) · في Docker: شبكة الحاويات في App:TrustedNetworks
            app.UseForwardedHeaders(TrustedForwarding(app.Configuration));

            // الأخطاء: استثناءات العمل تتحول لنفس الغلاف، وغير المتوقع بلا تفاصيل داخلية
            app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
            {
                var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

                // من طلب الخدمة أغلق الاتصال (المتصفح انتقل لصفحة أخرى) فأُلغي الاستعلام - لا أحد ينتظر الرد ولا عطل يُسجّل
                if (context.RequestAborted.IsCancellationRequested)
                {
                    context.Response.StatusCode = 499;
                    return;
                }

                switch (exception)
                {
                    case ValidationException validation:
                        await WriteAsync(context.Response, 400, validation.Message, new { fields = validation.Errors });
                        break;
                    case NotFoundException notFound:
                        await WriteAsync(context.Response, 404, notFound.Message);
                        break;
                    case ForbiddenException forbidden:
                        await WriteAsync(context.Response, 403, forbidden.Message);
                        break;
                    case BusinessException business:
                        await WriteAsync(context.Response, 400, business.Message);
                        break;
                    default:
                        context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Unhandled")
                            .LogError(exception, "خطأ غير متوقع في {Path}", context.Request.Path);
                        await WriteAsync(context.Response, 500, "حدث خطأ غير متوقع - حاول مرة أخرى");
                        break;
                }
            }));

            app.UseSerilogRequestLogging(options =>
            {
                // طلب ألغاه المتصفح (تنقّل أو إغلاق) ليس خطأ في النظام - لا يظهر في سجل الأخطاء
                options.GetLevel = (context, _, exception) =>
                    context.RequestAborted.IsCancellationRequested
                        ? Serilog.Events.LogEventLevel.Information
                        : exception != null || context.Response.StatusCode >= 500
                            ? Serilog.Events.LogEventLevel.Error
                            : Serilog.Events.LogEventLevel.Information;

                // صاحب الطلب يظهر مع الخطأ في «السجلات»
                options.EnrichDiagnosticContext = (diagnostics, context) =>
                {
                    var user = context.User;
                    if (user.Identity?.IsAuthenticated != true) return;
                    diagnostics.Set(BuildingBlocks.Shared.Logging.LogProperties.UserId, user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"));
                    diagnostics.Set(BuildingBlocks.Shared.Logging.LogProperties.UserName, user.FindFirstValue(ClaimTypes.Name));
                };
            });
            app.UseCors();
            // المصادقة قبل حد المحاولات: طلبات الخدمات الداخلية (رمز خدمة) معفاة
            app.UseAuthentication();
            app.UseRateLimiter();
            app.UseAuthorization();

            app.MapOpenApi("/openapi/{documentName}.json");
            app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthReportWriter.WriteAsync });
            app.MapControllers();

            return app;
        }

        private static async Task WriteAsync(HttpResponse response, int status, string message, object? data = null)
        {
            response.StatusCode = status;
            response.ContentType = "application/json";
            await response.WriteAsync(JsonSerializer.Serialize(new ApiResponse { Errors = message, Data = data, StatusCode = status.ToString() }, JsonOpts.Web));
        }

        // أخطاء التحقق: خريطة الحقول (data.fields) ليعرضها الجافاسكربت تحت كل حقل
        // المفاتيح بصيغة camelCase آخر جزء من المسار: "dto.Phone" و "$.phone" يصبحان "phone"
        private static Dictionary<string, string> FieldErrors(ModelStateDictionary state)
        {
            var fields = new Dictionary<string, string>();
            foreach (var (key, entry) in state)
            {
                var message = entry?.Errors.Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
                if (message == null) continue;
                var name = key.Split('.').Last().TrimStart('$').Trim('[', ']');
                if (name.Length == 0) continue;
                name = char.ToLowerInvariant(name[0]) + name[1..];
                fields.TryAdd(name, message);
            }
            return fields;
        }

        // البروكسيات الموثوقة: Loopback دائماً + الشبكات في الإعداد (مثل 172.16.0.0/12 لشبكة Docker)
        public static ForwardedHeadersOptions TrustedForwarding(IConfiguration configuration)
        {
            var options = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            };
            foreach (var cidr in configuration.GetSection("App:TrustedNetworks").Get<string[]>() ?? Array.Empty<string>())
            {
                if (System.Net.IPNetwork.TryParse(cidr, out var network))
                    options.KnownIPNetworks.Add(network);
            }
            return options;
        }
    }
}
