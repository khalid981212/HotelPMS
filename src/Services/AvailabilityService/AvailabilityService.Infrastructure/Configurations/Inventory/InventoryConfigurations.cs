using AvailabilityService.Domain.Entities.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AvailabilityService.Infrastructure.Configurations.Inventory;

public class TbRoomTypeInventoryConfiguration : IEntityTypeConfiguration<TbRoomTypeInventory>
{
    public void Configure(EntityTypeBuilder<TbRoomTypeInventory> builder)
    {
        builder.ToTable("TbRoomTypeInventories");
        builder.Property(x => x.RoomTypeName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(450);
        builder.Property(x => x.UpdatedBy).HasMaxLength(450);
        builder.Property(x => x.DeletedBy).HasMaxLength(450);

        builder.HasIndex(x => x.RoomTypeId).IsUnique();
        builder.HasIndex(x => new { x.PropertyId, x.IsBookable });
    }
}

public class TbInventoryDayConfiguration : IEntityTypeConfiguration<TbInventoryDay>
{
    public void Configure(EntityTypeBuilder<TbInventoryDay> builder)
    {
        // الاسم ثابت: جمل SQL الذرّية في InventoryDays تعتمد عليه
        builder.ToTable("TbInventoryDays");
        builder.Property(x => x.CreatedBy).HasMaxLength(450);
        builder.Property(x => x.UpdatedBy).HasMaxLength(450);
        builder.Property(x => x.DeletedBy).HasMaxLength(450);

        builder.HasIndex(x => new { x.RoomTypeId, x.Date }).IsUnique();
        builder.HasIndex(x => new { x.PropertyId, x.Date });
    }
}
