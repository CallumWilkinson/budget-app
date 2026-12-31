using System.Net;
using System.Net.Http.Json;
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
    public async Task Given_ABillDueToday_When_ItWasPaidYesterday_Then_TheActivityShowsYesterday()
    {
        // Given
        using var browser = await SignUpAsync();
        var id = await AddInternetAsync(browser, "Weekly");
        var yesterday = Due.AddDays(-1);

        // When
        await DoAsync(browser, $"bills/{id}/pay", new { due = Due, amount = 80_00, paidOn = yesterday });

        // Then
        (await GetAsync<EntryRow[]>(browser, $"entries/{yesterday:yyyy-MM}")).Should().Equal(new EntryRow("Spending", yesterday, 80_00, "Internet", "Everyday", null, "Home"));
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
    public async Task Given_NoBills_When_TheCalendarIsOpened_Then_ItIsAnEmptyCalendarFile()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var file = await DownloadAsync(browser, "bills/calendar.ics");

        // Then
        file.Should().Be(new Download("text/calendar", null, "BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//Budget Ledger//Bills//EN\r\nEND:VCALENDAR\r\n"));
    }

    [Fact]
    public async Task Given_RegularPay_When_ItComesIn_Then_TheAccountHasItAndTheNextOneIsDue()
    {
        // Given
        using var browser = await SignUpAsync();
        var account = await OpenAccountAsync(browser, "Everyday", 100_00);
        var id = await AddAsync(browser, "bills", new { name = "Pay", accountId = account, envelopeId = (Guid?)null, toAccountId = (Guid?)null, amount = 900_00, firstDue = Due, every = "Weekly" });

        // When
        await DoAsync(browser, $"bills/{id}/pay", new { due = Due, amount = 950_00, paidOn = Due });

        // Then
        (await GetAsync<BillRow[]>(browser, "bills")).Should().Equal(new BillRow("Pay", 950_00, Due.AddDays(7), "Weekly", "Everyday", null));
    }

    [Fact]
    public async Task Given_ARegularTransfer_When_ItIsMade_Then_TheMoneyIsInTheOtherAccount()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var savings = await OpenAccountAsync(browser, "Savings", 0);
        var id = await AddAsync(browser, "bills", new { name = "Save", accountId = everyday, envelopeId = (Guid?)null, toAccountId = savings, amount = 20_00, firstDue = Due, every = "Weekly" });

        // When
        await DoAsync(browser, $"bills/{id}/pay", new { due = Due, amount = 30_00, paidOn = Due });

        // Then
        (await GetAsync<AccountRow[]>(browser, "accounts")).Select(account => (account.Name, account.Balance)).Should().Equal(("Everyday", 70_00), ("Savings", 30_00));
    }

    [Fact]
    public async Task Given_ABill_When_ItBecomesATransfer_Then_TheChangeIsSaved()
    {
        // Given
        using var browser = await SignUpAsync();
        var id = await AddInternetAsync(browser, "Monthly");
        var savings = await OpenAccountAsync(browser, "Savings", 0);
        var bill = (await GetAsync<PlacedBillRow[]>(browser, "bills")).Single();

        // When
        await ChangeBillAsync(browser, id, new { due = Due, name = "Save", bill.AccountId, envelopeId = (Guid?)null, toAccountId = savings, amount = 90_00, firstDue = Due, every = "Monthly" });

        // Then
        (await GetAsync<TransferRow[]>(browser, "bills")).Should().Equal(new TransferRow("Save", "Everyday", "Savings", savings, null));
    }

    [Fact]
    public async Task Given_ABill_When_ItIsChanged_Then_TheChangeIsSaved()
    {
        // Given
        using var browser = await SignUpAsync();
        var id = await AddInternetAsync(browser, "Monthly");
        var bill = (await GetAsync<PlacedBillRow[]>(browser, "bills")).Single();

        // When
        await ChangeBillAsync(browser, id, new { due = Due, name = "Fibre", bill.AccountId, bill.EnvelopeId, toAccountId = (Guid?)null, amount = 90_00, firstDue = Due.AddDays(3), every = "Quarterly" });

        // Then
        (await GetAsync<BillRow[]>(browser, "bills")).Should().Equal(new BillRow("Fibre", 90_00, Due.AddDays(3), "Quarterly", "Everyday", "Home"));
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
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "That one was already stopped."));
    }

    [Fact]
    public async Task Given_AFrequencyThatDoesNotExist_When_ABillIsAdded_Then_ItIsRefused()
    {
        // Given
        using var browser = await SignUpAsync();
        var account = await OpenAccountAsync(browser, "Everyday", 100_00);
        var envelope = await CreateEnvelopeAsync(browser, "Home");

        // When
        var answer = await SendForAnswerAsync(browser, "bills", new { name = "Rent", accountId = account, envelopeId = envelope, toAccountId = (Guid?)null, amount = 1, firstDue = Due, every = 9 });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "Choose how often the bill comes."));
    }

    [Fact]
    public async Task Given_ABill_When_ItIsChangedWithoutSayingItsEnvelope_Then_ItDoesNotBecomeIncome()
    {
        // Given
        using var browser = await SignUpAsync();
        var id = await AddInternetAsync(browser, "Monthly");
        var bill = (await GetAsync<PlacedBillRow[]>(browser, "bills")).Single();

        // When
        using var response = await browser.PutAsJsonAsync(new Uri($"/api/bills/{id}", UriKind.Relative), new { due = Due, name = "Internet", bill.AccountId, toAccountId = (Guid?)null, amount = 75_00, firstDue = Due, every = "Monthly" });

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Given_AnAccount_When_ABillIsAddedWithoutSayingWhetherItIsATransfer_Then_ItDoesNotBecomeIncome()
    {
        // Given
        using var browser = await SignUpAsync();
        var account = await OpenAccountAsync(browser, "Everyday", 100_00);

        // When
        var answer = await SendForStatusAsync(browser, "bills", new { name = "Save", accountId = account, envelopeId = (Guid?)null, amount = 1, firstDue = Due, every = "Monthly" });

        // Then
        answer.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Given_ABillDueToday_When_LookingAhead_Then_TheAccountShowsWhatIsLeftAfterIt()
    {
        // Given
        using var browser = await SignUpAsync();
        await AddInternetAsync(browser, "Yearly");

        // When
        var ahead = await GetAsync<AccountAheadRow[]>(browser, "bills/ahead");

        // Then
        (ahead.Single().Name, ahead.Single().ComingUp.Single()).Should().Be(("Everyday", new ComingUpRow(Due, "Internet", -75_00, 25_00)));
    }

    [Fact]
    public async Task Given_PayThatCameThreeWeeksInARow_When_RegularPaymentsAreFound_Then_ItIsOne()
    {
        // Given
        using var browser = await SignUpAsync();
        var account = await OpenAccountAsync(browser, "Everyday", 100_00);

        foreach (var weeksAgo in new[] { 3, 2, 1 })
        {
            await DoAsync(browser, "entries/income", new { accountId = account, amount = 900_00, date = Due.AddDays(-7 * weeksAgo), description = "Pay" });
        }

        // When
        var regular = await GetAsync<RegularRow[]>(browser, "bills/regular");

        // Then
        regular.Should().Equal(new RegularRow("Pay", 900_00, Due, "Weekly", account, null));
    }

    /// <summary>Adds an internet bill of $75 due today, for a household with $100.</summary>
    /// <param name="browser">The signed-in household.</param>
    /// <param name="every">How often it comes.</param>
    private static async Task<Guid> AddInternetAsync(HttpClient browser, string every)
    {
        var account = await OpenAccountAsync(browser, "Everyday", 100_00);
        var envelope = await CreateEnvelopeAsync(browser, "Home");

        return await AddAsync(browser, "bills", new { name = "Internet", accountId = account, envelopeId = envelope, toAccountId = (Guid?)null, amount = 75_00, firstDue = Due, every });
    }

    private static async Task ChangeBillAsync(HttpClient browser, Guid id, object body)
    {
        using var response = await browser.PutAsJsonAsync(new Uri($"/api/bills/{id}", UriKind.Relative), body);
        response.EnsureSuccessStatusCode();
    }

    private sealed record AccountAheadRow(string Name, ComingUpRow[] ComingUp);

    private sealed record ComingUpRow(DateOnly Date, string Name, long Change, long Balance);

    private sealed record RegularRow(string Name, long Amount, DateOnly Due, string Every, Guid AccountId, Guid? EnvelopeId);

    private sealed record TransferRow(string Name, string Account, string? ToAccount, Guid? ToAccountId, Guid? EnvelopeId);

    private sealed record PlacedBillRow(Guid AccountId, Guid EnvelopeId);
}
