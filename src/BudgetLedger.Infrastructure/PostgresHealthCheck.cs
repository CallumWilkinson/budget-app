using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace BudgetLedger.Infrastructure;

/// <summary>
/// Healthy when PostgreSQL answers a query. The health check service reports any exception as Unhealthy.
/// </summary>
/// <param name="dataSource">The application's PostgreSQL connection pool.</param>
internal sealed class PostgresHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand("SELECT 1");
        await command.ExecuteScalarAsync(cancellationToken);

        return HealthCheckResult.Healthy();
    }
}
