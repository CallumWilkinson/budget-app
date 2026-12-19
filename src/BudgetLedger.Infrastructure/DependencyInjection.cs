using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BudgetLedger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton(NpgsqlDataSource.Create(connectionString));
        services.AddHealthChecks().AddCheck<PostgresHealthCheck>("postgres");

        return services;
    }
}
