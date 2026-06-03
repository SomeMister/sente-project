using Microsoft.EntityFrameworkCore;
using Sente.Modules.Warehouse.Domain;

namespace Sente.Modules.Warehouse.Application;

public interface IWarehouseDbContext
{
    DbSet<WzDocument> WzDocuments { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
