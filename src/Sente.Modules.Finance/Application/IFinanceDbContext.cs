using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Application;

public interface IFinanceDbContext
{
    DbSet<Settlement> Settlements { get; }
    DbSet<AppSettings> AppSettings { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
