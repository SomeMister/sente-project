using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sente.Modules.Warehouse.Infrastructure;

namespace Sente.Modules.Warehouse;

public static class WarehouseModule
{
    public static IServiceCollection AddWarehouseModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(WarehouseModule).Assembly));
        return services;
    }

    public static void ConfigureWarehouseEntities(this ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new WzDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new WzLineItemConfiguration());
    }
}
