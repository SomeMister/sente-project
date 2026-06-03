using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance;
using Sente.Modules.Finance.Application;
using Sente.Modules.Finance.Domain;
using Sente.Modules.Warehouse;
using Sente.Modules.Warehouse.Application;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Api.Data;

public class AppDbContext : DbContext, IWarehouseDbContext, IFinanceDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<WzDocument> WzDocuments => Set<WzDocument>();
    public DbSet<WzLineItem> WzLineItems => Set<WzLineItem>();
    public DbSet<Settlement> Settlements => Set<Settlement>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigureWarehouseEntities();
        modelBuilder.ConfigureFinanceEntities();
    }
}
