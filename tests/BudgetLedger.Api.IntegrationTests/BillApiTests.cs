using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class BillApiTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    private static readonly DateOnly Due = TodayInMelbourne();

    [Fact]
    public async Task Given_ABill_When_TwoPeoplePayItAtOnce_Then_ItIsPaidOnce()
    {
        // Given
        using var browser = await SignUpAsync();
        var id = await AddInternetAsync(browser, "Weekly");

        // When
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SendForStatusAsync(browser, $"bills/{id}/pay", new { due = Due, amount = 80_00, paidOn = Due })));

        // Then
        (await GetAsync<AccountRow[]>(browser, "accounts")).Single().Balance.Should().Be(20_00);
    }

    [Fact]
    public async Task Given_ABill_When_ItIsSkippedAndReadAgain_Then_ItsNextDateIsSaved()
    {
        // Given
        using var browser = await SignUpAsync();
        var id = await AddInternetAsync(browser, "Fortnightly");

        // When
        await DoAsync(browser, $"bills/{id}/skip", new { due = Due });

        // Then
        (await GetAsync<BillRow[]>(browser, "bills")).Should().Equal(new BillRow("Internet", 75_00, Due.AddDays(14), "Fortnightly", "Everyday", "Home"));
    }

    [Fact]
    public async Task Given_ABill_When_ItIsStopped_Then_ItIsGone()
    {
        // Given
        using var browser = await SignUpAsync();
        var id = await AddInternetAsync(browser, "Yearly");

        // When
        await DoAsync(browser, $"bills/{id}/stop", new { });

        // Then
        (await GetAsync<BillRow[]>(browser, "bills")).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ABill_When_SomebodyElsePaysIt_Then_TheyAreRefused()
    {
        // Given
        using var browser = await SignUpAsync();
        using var stranger = await SignUpAsync();
        var id = await AddInternetAsync(browser, "Monthly");

        // When
        var answer = await SendForAnswerAsync(stranger, $"bills/{id}/pay", new { due = Due, amount = 80_00, paidOn = Due });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "That bill was already stopped."));
    }

    [Fact]
    public async Task Given_AFrequencyThatDoesNotExist_When_ABillIsAdded_Then_ItIsRefused()
    {
        // Given
        using var browser = await SignUpAsync();
        var account = await OpenAccountAsync(browser, "Everyday", 100_00);
        var envelope = await CreateEnvelopeAsync(browser, "Home");

        // When
        var answer = await SendForAnswerAsync(browser, "bills", new { name = "Rent", accountId = account, envelopeId = envelope, amount = 1, firstDue = Due, every = 9 });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "Choose how often the bill comes."));
    }

    /// <summary>Adds an internet bill of $75 due today, for a household with $100.</summary>
    /// <param name="browser">The signed-in household.</param>
    /// <param name="every">How often it comes.</param>
    private static async Task<Guid> AddInternetAsync(HttpClient browser, string every)
    {
        var account = await OpenAccountAsync(browser, "Everyday", 100_00);
        var envelope = await CreateEnvelopeAsync(browser, "Home");

        return await AddAsync(browser, "bills", new { name = "Internet", accountId = account, envelopeId = envelope, amount = 75_00, firstDue = Due, every });
    }
}
