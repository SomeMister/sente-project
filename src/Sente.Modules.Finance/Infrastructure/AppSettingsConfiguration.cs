using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Infrastructure;

public class AppSettingsConfiguration : IEntityTypeConfiguration<AppSettings>
{
    public void Configure(EntityTypeBuilder<AppSettings> builder)
    {
        builder.ToTable("fin_settings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreditLimit).HasPrecision(18, 4);
    }
}
