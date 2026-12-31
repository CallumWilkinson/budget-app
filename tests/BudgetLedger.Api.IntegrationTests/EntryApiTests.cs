using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class EntryApiTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    [Fact]
    public async Task Given_EachKindOfEntry_When_TheMonthIsListed_Then_TheyAreNewestFirstWithNames()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var savings = await OpenAccountAsync(browser, "Savings", 0);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 50_00, date = "2026-01-01", description = "Pay" });
        await AddAsync(browser, "entries/refund", new { accountId = everyday, envelopeId = groceries, amount = 3_00, date = "2026-01-31", description = "Milk" });
        await AddAsync(browser, "entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 20_00, date = "2026-01-10", description = "Shop" });
        await AddAsync(browser, "entries/transfer", new { fromAccountId = everyday, toAccountId = savings, amount = 10_00, date = "2026-01-10", description = "Save" });
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 9_00, date = "2026-02-01", description = "Next month" });

        // When
        var entries = await GetAsync<EntryRow[]>(browser, "entries/2026-01");

        // Then
        entries.Should().Equal(
            new EntryRow("Refund", new DateOnly(2026, 1, 31), 3_00, "Milk", "Everyday", null, "Groceries"),
            new EntryRow("Transfer", new DateOnly(2026, 1, 10), 10_00, "Save", "Everyday", "Savings", null),
            new EntryRow("Spending", new DateOnly(2026, 1, 10), 20_00, "Shop", "Everyday", null, "Groceries"),
            new EntryRow("Income", new DateOnly(2026, 1, 1), 50_00, "Pay", "Everyday", null, null));
    }

    [Fact]
    public async Task Given_APurchaseWithAMissingPart_When_ItIsSplit_Then_ItIsRefused()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var food = await CreateEnvelopeAsync(browser, "Food");

        // When
        var answer = await SendForAnswerAsync(browser, "entries/split", new { accountId = everyday, date = "2026-01-10", description = "", parts = new[] { new { envelopeId = food, amount = 30_00 }, null } });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "Split it between 2 and 20 envelopes."));
    }

    [Fact]
    public async Task Given_ABankThatSaysLess_When_TheBalanceIsCorrected_Then_TheDifferenceIsInTheActivity()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);

        // When
        await CorrectBalanceAsync(browser, everyday, 85_00);

        // Then
        (await GetAsync<EntryRow[]>(browser, $"entries/{TodayInMelbourne():yyyy-MM}"))
            .Should().Equal(new EntryRow("Correction", TodayInMelbourne(), -15_00, "", "Everyday", null, null));
    }

    [Fact]
    public async Task Given_TwoHouseholds_When_OneDownloadsItsEntries_Then_TheFileHoldsOnlyItsOwn()
    {
        // Given
        using var browser = await SignUpAsync();
        using var stranger = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var theirs = await OpenAccountAsync(stranger, "Theirs", 100_00);
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 50_00, date = "2026-01-15", description = "Caf\u00e9" });
        await AddAsync(stranger, "entries/income", new { accountId = theirs, amount = 1_00, date = "2026-01-15", description = "Secret" });

        // When
        var file = await DownloadAsync(browser, "entries/export");

        // Then
        file.Should().Be(new Download("text/csv", "budget.csv", "\uFEFFDate,Kind,Amount,Description,Account,To account,Envelope\r\n2026-01-15,Income,50.00,\"Caf\u00e9\",\"Everyday\",\"\",\"\""));
    }

    [Fact]
    public async Task Given_TwoHouseholds_When_OneLooksForAnEntry_Then_ItFindsOnlyItsOwn()
    {
        // Given
        using var browser = await SignUpAsync();
        using var stranger = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var theirs = await OpenAccountAsync(stranger, "Theirs", 100_00);
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 50_00, date = "2026-01-15", description = "Tea & cake" });
        await AddAsync(stranger, "entries/income", new { accountId = theirs, amount = 1_00, date = "2026-01-15", description = "Tea & cake" });

        // When
        var found = await GetAsync<EntryRow[]>(browser, "entries/find?text=tea%20%26");

        // Then
        found.Should().Equal(new EntryRow("Income", new DateOnly(2026, 1, 15), 50_00, "Tea & cake", "Everyday", null, null));
    }

    [Theory]
    [InlineData("entries/find?page=2&text=tea")]
    [InlineData("entries/find?Text=tea")]
    public async Task Given_AnUnusualSearch_When_ItIsAsked_Then_TheEntryIsStillFound(string path)
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 50_00, date = "2026-01-15", description = "Tea" });
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 1_00, date = "2026-01-16", description = "Pay 2" });

        // When
        var found = await GetAsync<EntryRow[]>(browser, path);

        // Then
        found.Should().Equal(new EntryRow("Income", new DateOnly(2026, 1, 15), 50_00, "Tea", "Everyday", null, null));
    }

    [Fact]
    public async Task Given_ARefundWithTheWrongAmount_When_ItIsFixed_Then_OnlyTheNewOneIsThere()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var food = await CreateEnvelopeAsync(browser, "Food");
        var mistake = await AddAsync(browser, "entries/refund", new { accountId = everyday, envelopeId = food, amount = 3_00, date = "2026-01-15", description = "Milk" });

        // When
        await AddAsync(browser, "entries/refund", new { accountId = everyday, envelopeId = food, amount = 4_00, date = "2026-01-15", description = "Milk", replaces = mistake });

        // Then
        (await GetAsync<EntryRow[]>(browser, "entries/2026-01")).Should().Equal(new EntryRow("Refund", new DateOnly(2026, 1, 15), 4_00, "Milk", "Everyday", null, "Food"));
    }

    [Fact]
    public async Task Given_ATransferWithTheWrongAmount_When_ItIsFixed_Then_OnlyTheNewOneIsThere()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var savings = await OpenAccountAsync(browser, "Savings", 0);
        var mistake = await AddAsync(browser, "entries/transfer", new { fromAccountId = everyday, toAccountId = savings, amount = 10_00, date = "2026-01-15", description = "Save" });

        // When
        await AddAsync(browser, "entries/transfer", new { fromAccountId = everyday, toAccountId = savings, amount = 20_00, date = "2026-01-15", description = "Save", replaces = mistake });

        // Then
        (await GetAsync<EntryRow[]>(browser, "entries/2026-01")).Should().Equal(new EntryRow("Transfer", new DateOnly(2026, 1, 15), 20_00, "Save", "Everyday", "Savings", null));
    }

    [Fact]
    public async Task Given_AnEntry_When_Undone_Then_ItLeavesTheList()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var mistake = await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 50_00, date = "2026-01-15", description = "Mistake" });

        // When
        await DoAsync(browser, $"entries/{mistake}/undo", new { });

        // Then
        (await GetAsync<EntryRow[]>(browser, "entries/2026-01")).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AnEntry_When_Undone_Then_TheAccountIsAsItWasBefore()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var mistake = await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 50_00, date = "2026-01-15", description = "Mistake" });

        // When
        await DoAsync(browser, $"entries/{mistake}/undo", new { });

        // Then
        (await GetAsync<AccountRow[]>(browser, "accounts")).Should().Equal(new AccountRow("Everyday", 100_00));
    }

    [Fact]
    public async Task Given_AWrongEntry_When_ItIsReplaced_Then_OnlyTheRightOneIsListed()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        var wrong = await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 5_00, date = "2026-01-15", description = "Shop" });

        // When
        await AddAsync(browser, "entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 50_00, date = "2026-01-16", description = "Shop", replaces = wrong });

        // Then
        (await GetAsync<EntryRow[]>(browser, "entries/2026-01"))
            .Should().Equal(new EntryRow("Spending", new DateOnly(2026, 1, 16), 50_00, "Shop", "Everyday", null, "Groceries"));
    }

    [Fact]
    public async Task Given_AWrongEntry_When_ItsReplacementIsRefused_Then_TheOldOneStays()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var wrong = await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 5_00, date = "2026-01-15", description = "Pay" });

        // When
        await SendForStatusAsync(browser, "entries/income", new { accountId = everyday, amount = 0, date = "2026-01-15", description = "Pay", replaces = wrong });

        // Then
        (await GetAsync<EntryRow[]>(browser, "entries/2026-01"))
            .Should().Equal(new EntryRow("Income", new DateOnly(2026, 1, 15), 5_00, "Pay", "Everyday", null, null));
    }

    [Fact]
    public async Task Given_AnotherHouseholdsEntry_When_SomebodyTriesToReplaceIt_Then_ItIsRefused()
    {
        // Given
        using var neighbours = await SignUpAsync();
        var theirs = await OpenAccountAsync(neighbours, "Theirs", 100_00);
        var entry = await AddAsync(neighbours, "entries/income", new { accountId = theirs, amount = 5_00, date = "2026-01-15", description = "Pay" });
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);

        // When
        var answer = await SendForAnswerAsync(browser, "entries/income", new { accountId = everyday, amount = 9_00, date = "2026-01-15", description = "Pay", replaces = entry });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "That entry doesn't exist or was already undone."));
    }

    [Fact]
    public async Task Given_TwoHouseholds_When_OneListsEntries_Then_ItNeverSeesTheOthers()
    {
        // Given
        using var neighbours = await SignUpAsync();
        var privateAccount = await OpenAccountAsync(neighbours, "Private", 100_00);
        await AddAsync(neighbours, "entries/income", new { accountId = privateAccount, amount = 50_00, date = "2026-01-15", description = "Private" });
        using var browser = await SignUpAsync();

        // When
        var entries = await GetAsync<EntryRow[]>(browser, "entries/2026-01");

        // Then
        entries.Should().BeEmpty();
    }
}
