using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Application;

public interface IWarehouseDbContext
{
    DbSet<WzDocument> WzDocuments { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
