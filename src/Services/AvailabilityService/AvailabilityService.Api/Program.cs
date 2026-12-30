using AvailabilityService.Api.Infrastructure;
using AvailabilityService.Application;
using AvailabilityService.Application.Common.External;
using AvailabilityService.Application.Features.Inventory.EventHandlers;
using AvailabilityService.Infrastructure;
using AvailabilityService.Infrastructure.Data;
using BuildingBlocks.Api.Extensions;
using BuildingBlocks.Application.IntegrationEvents;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Messaging;

// خدمة الإتاحة (Availability Service): المخزون يوماً بيوم · الحجز المؤقت الذرّي · إيقاف البيع · الربط مع القنوات (iCal)
// تستهلك RoomTypeInventoryChanged من خدمة الفنادق (RabbitMQ) · قاعدة بيانات HotelPMS_Availability
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection فارغ - ضعه في appsettings");

builder.Services.AddApplicationLayer();
builder.Services.AddInfrastructureLayer(connectionString);

// الأحداث: تستهلك مخزون أنواع الغرف من خدمة الفنادق
builder.Services.AddMessaging<AvailabilityDbContext>(builder.Configuration, events => events
    .Subscribe<RoomTypeInventoryChanged, RoomTypeInventoryChangedHandler>());

builder.Services.AddHostedService<HoldExpiryWorker>();

// الربط مع القنوات الأخرى (iCal): جلب تقاويمها كل 15 دقيقة
builder.Services.AddHttpClient<IChannelCalendarFetcher, ChannelCalendarFetcher>(c => c.Timeout = TimeSpan.FromSeconds(20))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHostedService<ChannelSyncWorker>();
builder.Services.AddHealthChecks().AddDbContextCheck<AvailabilityDbContext>("database");

var app = builder.Build();

app.UseServiceDefaults();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<IWebInitialization>();
    await initializer.InitializeAsync();
}

app.Run();
