using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Infrastructure;

public class WzDocumentConfiguration : IEntityTypeConfiguration<WzDocument>
{
    public void Configure(EntityTypeBuilder<WzDocument> builder)
    {
        builder.ToTable("wh_wz_documents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Number).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Number).IsUnique();
        builder.Property(x => x.ContractorEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>();
        builder.HasMany(x => x.ItemsList)
            .WithOne()
            .HasForeignKey(x => x.WzDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.ItemsList).HasField("_itemsList");
    }
}
