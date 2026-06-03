using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Infrastructure;

public class SettlementConfiguration : IEntityTypeConfiguration<Settlement>
{
    public void Configure(EntityTypeBuilder<Settlement> builder)
    {
        builder.ToTable("fin_settlements");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ContractorEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Status).HasConversion<string>();
        builder.Property(x => x.WzDocumentNumber).HasMaxLength(20).IsRequired();
    }
}
