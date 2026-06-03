using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Sente.Modules.Warehouse.Application;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Tests;

public class TestWarehouseDbContext(DbContextOptions<TestWarehouseDbContext> options)
    : DbContext(options), IWarehouseDbContext
{
    public DbSet<WzDocument> WzDocuments => Set<WzDocument>();
    public DbSet<WzLineItem> WzLineItems => Set<WzLineItem>();

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        => Database.BeginTransactionAsync(cancellationToken);
}
