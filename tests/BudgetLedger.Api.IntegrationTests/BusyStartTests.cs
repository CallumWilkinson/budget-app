using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

/// <summary>
/// Has its own API and database, so that nothing has been saved before the test starts.
/// </summary>
/// <param name="factory">The API under test.</param>
public sealed class BusyStartTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    [Fact]
    public async Task Given_AnApiThatJustStarted_When_MoreRequestsArriveThanItHasDatabaseConnections_Then_AllAreSaved()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        await Task.WhenAll(Enumerable.Range(1, 150).Select(number => OpenAccountAsync(browser, $"Account {number}", number)));

        // Then
        (await GetAsync<AccountRow[]>(browser, "accounts")).Should().HaveCount(150);
    }
}
