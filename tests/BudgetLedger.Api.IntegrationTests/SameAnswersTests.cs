using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

/// <summary>
/// The browser version has no server, so it answers for itself. These stop the two from drifting apart.
/// </summary>
/// <param name="factory">The API under test.</param>
public sealed class SameAnswersTests(PostgresApiFactory factory) : SameAnswersTestBase(factory)
{
    [Fact]
    public async Task Given_TheSameHousehold_When_ItUsesEveryAddress_Then_TheApiAndTheLocalAppAnswerTheSame()
    {
        // Given
        var expected = await UseTheApiAsync();

        // When
        var actual = await UseTheLocalAppAsync();

        // Then
        WriteDown(actual).Should().Be(WriteDown(expected));
    }

    [Fact]
    public async Task Given_EveryAddressOfTheApi_When_TheLocalAppIsCompared_Then_NoAddressIsLeftOut()
    {
        // Given
        var addresses = ListAddresses();

        // When
        var compared = await UseTheLocalAppAsync();

        // Then
        compared.Select(exchange => exchange.Address).Distinct(StringComparer.Ordinal).Should().BeEquivalentTo(addresses);
    }

    [Fact]
    public async Task Given_AHouseholdThatDoesEverything_When_ItUsesTheLocalApp_Then_OnlyTheExamplesAreRefused()
    {
        // Given
        string[] refused = ["POST examples", "POST examples/clear"];

        // When
        var exchanges = await UseTheLocalAppAsync();

        // Then
        exchanges.Where(exchange => exchange.Status != 200).Select(exchange => exchange.Address).Should().Equal(refused);
    }

    [Fact]
    public async Task Given_NobodySignedIn_When_EveryAddressButSigningInIsAsked_Then_NoneAnswers()
    {
        // Given
        using var stranger = NewBrowser();

        // When
        var statuses = await AskEveryAddressAsync(stranger, except: ["GET info", "POST auth/register", "POST auth/login"]);

        // Then
        statuses.Distinct().Should().Equal(HttpStatusCode.Unauthorized);
    }
}
