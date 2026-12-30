using AvailabilityService.Domain.Entities.Holds;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvailabilityService.Infrastructure.Configurations.Holds;

public class TbHoldConfiguration : IEntityTypeConfiguration<TbHold>
{
    public void Configure(EntityTypeBuilder<TbHold> builder)
    {
        builder.ToTable("TbHolds");
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(50);
        builder.Property(x => x.CreatedBy).HasMaxLength(450);
        builder.Property(x => x.UpdatedBy).HasMaxLength(450);
        builder.Property(x => x.DeletedBy).HasMaxLength(450);
        builder.Ignore(x => x.Nights);

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => new { x.Status, x.ExpiresAt });
        builder.HasIndex(x => x.Reference);
    }
}
