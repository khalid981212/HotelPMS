using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Infrastructure.Messaging
{
    public static class MessagingModelBuilderExtensions
    {
        // جدولا Outbox و Inbox في قاعدة بيانات كل خدمة تستخدم الرسائل
        public static ModelBuilder ApplyMessaging(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OutboxMessage>(builder =>
            {
                builder.ToTable("TbOutboxMessages");
                builder.HasKey(x => x.Id);
                builder.Property(x => x.Id).ValueGeneratedNever();
                builder.Property(x => x.Type).HasMaxLength(200).IsRequired();
                builder.Property(x => x.Payload).IsRequired();
                builder.Property(x => x.Error).HasMaxLength(2000);
                builder.HasIndex(x => new { x.ProcessedAt, x.OccurredAt });
            });

            modelBuilder.Entity<InboxMessage>(builder =>
            {
                builder.ToTable("TbInboxMessages");
                builder.HasKey(x => new { x.Id, x.Consumer });
                builder.Property(x => x.Consumer).HasMaxLength(200);
                builder.Property(x => x.Type).HasMaxLength(200).IsRequired();
            });

            return modelBuilder;
        }
    }
}
