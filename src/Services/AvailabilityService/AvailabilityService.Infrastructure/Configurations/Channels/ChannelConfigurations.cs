using AvailabilityService.Domain.Entities.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvailabilityService.Infrastructure.Configurations.Channels;

public class TbChannelLinkConfiguration : IEntityTypeConfiguration<TbChannelLink>
{
    public void Configure(EntityTypeBuilder<TbChannelLink> builder)
    {
        builder.ToTable("TbChannelLinks");
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ImportUrl).HasMaxLength(1000);
        builder.Property(x => x.ExportToken).HasMaxLength(64).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(450);
        builder.Property(x => x.UpdatedBy).HasMaxLength(450);
        builder.Property(x => x.DeletedBy).HasMaxLength(450);

        builder.HasIndex(x => x.ExportToken).IsUnique();
        builder.HasIndex(x => new { x.PropertyId, x.RoomTypeId });
    }
}

public class TbChannelBlockConfiguration : IEntityTypeConfiguration<TbChannelBlock>
{
    public void Configure(EntityTypeBuilder<TbChannelBlock> builder)
    {
        builder.ToTable("TbChannelBlocks");
        builder.Property(x => x.Uid).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(200);
        builder.Property(x => x.CreatedBy).HasMaxLength(450);
        builder.Property(x => x.UpdatedBy).HasMaxLength(450);
        builder.Property(x => x.DeletedBy).HasMaxLength(450);

        builder.HasOne(x => x.Link).WithMany(l => l.Blocks).HasForeignKey(x => x.LinkId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.LinkId, x.StartDate });
    }
}
