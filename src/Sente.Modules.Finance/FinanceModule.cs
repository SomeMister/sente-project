using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sente.Modules.Finance.Infrastructure;

namespace Sente.Modules.Finance;

public static class FinanceModule
{
    public static IServiceCollection AddFinanceModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(FinanceModule).Assembly));
        return services;
    }

    public static void ConfigureFinanceEntities(this ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new SettlementConfiguration());
        modelBuilder.ApplyConfiguration(new AppSettingsConfiguration());
    }
}
