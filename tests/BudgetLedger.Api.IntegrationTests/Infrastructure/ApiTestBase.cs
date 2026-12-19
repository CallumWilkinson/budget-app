using Microsoft.AspNetCore.Mvc.Testing;

namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public abstract class ApiTestBase<TFactory>(TFactory factory) : IClassFixture<TFactory>
    where TFactory : WebApplicationFactory<Program>
{
    protected async Task<HealthResponse> GetHealthAsync()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        return new HealthResponse(response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
