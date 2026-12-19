using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class HealthEndpointTests(PostgresApiFactory factory) : ApiTestBase<PostgresApiFactory>(factory)
{
    [Fact]
    public async Task Given_ReachableDatabase_When_HealthRequested_Then_ReportsHealthy()
    {
        // Given
        var expected = new HealthResponse(HttpStatusCode.OK, "Healthy");

        // When
        var actual = await GetHealthAsync();

        // Then
        actual.Should().Be(expected);
    }
}
