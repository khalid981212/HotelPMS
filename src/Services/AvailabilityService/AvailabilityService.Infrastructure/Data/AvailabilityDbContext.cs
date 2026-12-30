using AvailabilityService.Domain.Entities.Channels;
using AvailabilityService.Domain.Entities.Holds;
using AvailabilityService.Domain.Entities.Inventory;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;

namespace AvailabilityService.Infrastructure.Data
{
    // قاعدة بيانات خدمة الإتاحة وحدها (HotelPMS_Availability)
    public class AvailabilityDbContext : DbContext
    {
        public AvailabilityDbContext(DbContextOptions<AvailabilityDbContext> options)
            : base(options)
        {
        }

        // المخزون
        public DbSet<TbRoomTypeInventory> TbRoomTypeInventories { get; set; }
        public DbSet<TbInventoryDay> TbInventoryDays { get; set; }

        // الحجوزات المؤقتة
        public DbSet<TbHold> TbHolds { get; set; }

        // الربط مع القنوات الأخرى (iCal)
        public DbSet<TbChannelLink> TbChannelLinks { get; set; }
        public DbSet<TbChannelBlock> TbChannelBlocks { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AvailabilityDbContext).Assembly);
            modelBuilder.ApplySoftDeleteFilter();

            // Outbox / Inbox لأحداث RabbitMQ
            modelBuilder.ApplyMessaging();
        }
    }
}
