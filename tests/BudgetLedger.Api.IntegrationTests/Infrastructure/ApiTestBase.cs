namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public abstract class ApiTestBase(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    protected async Task<string> GetHealthStatusAsync()
    {
        using var client = factory.CreateClient();

        return await client.GetStringAsync(new Uri("/health", UriKind.Relative));
    }
}
