namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public abstract class ApiTestBase(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    protected async Task<HealthResponse> GetHealthAsync()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        return new HealthResponse(response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
