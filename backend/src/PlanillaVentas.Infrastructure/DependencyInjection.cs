using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlanillaVentas.Infrastructure.Persistence;

namespace PlanillaVentas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        var database = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions();

        services.AddDbContext<AppDbContext>(options =>
        {
            if (!string.Equals(database.Provider, "postgresql", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Unsupported provider '{database.Provider}'. MVP baseline supports only postgresql.");
            }

            options.UseNpgsql(database.ConnectionString);
        });

        return services;
    }
}
