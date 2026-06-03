using Microsoft.EntityFrameworkCore;
using Sente.Modules.Finance.Application;
using Sente.Modules.Finance.Domain;

namespace Sente.Modules.Finance.Tests;

public class TestFinanceDbContext(DbContextOptions<TestFinanceDbContext> options)
    : DbContext(options), IFinanceDbContext
{
    public DbSet<Settlement> Settlements => Set<Settlement>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();
}
