using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Infrastructure;

public class WzLineItemConfiguration : IEntityTypeConfiguration<WzLineItem>
{
    public void Configure(EntityTypeBuilder<WzLineItem> builder)
    {
        builder.ToTable("wh_wz_line_items");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ProductName).HasMaxLength(256).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(18, 4);
    }
}
