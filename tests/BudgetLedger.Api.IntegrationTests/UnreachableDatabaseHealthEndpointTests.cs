using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class UnreachableDatabaseHealthEndpointTests(UnreachableDatabaseApiFactory factory)
    : ApiTestBase<UnreachableDatabaseApiFactory>(factory)
{
    [Fact]
    public async Task Given_UnreachableDatabase_When_HealthRequested_Then_ReportsUnhealthy()
    {
        // Given
        var expected = new HealthResponse(HttpStatusCode.ServiceUnavailable, "Unhealthy");

        // When
        var actual = await GetHealthAsync();

        // Then
        actual.Should().Be(expected);
    }
}
