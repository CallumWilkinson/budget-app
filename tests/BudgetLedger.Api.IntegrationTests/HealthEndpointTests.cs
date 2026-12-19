using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class HealthEndpointTests(PostgresApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Given_ReachableDatabase_When_HealthRequested_Then_ReportsHealthy()
    {
        // Given
        const string expected = "Healthy";

        // When
        var status = await GetHealthStatusAsync();

        // Then
        status.Should().Be(expected);
    }
}
