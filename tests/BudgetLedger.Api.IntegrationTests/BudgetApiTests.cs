using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class BudgetApiTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    [Fact]
    public async Task Given_ANewHousehold_When_ItCreatesSeveralEnvelopes_Then_AllAreInTheBudget()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        await DoAsync(browser, "envelopes/many", new { envelopes = new[] { new { name = "Rent", group = "Home" }, new { name = "Groceries", group = "Day to day" } } });

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Envelopes.Select(envelope => envelope.Name).Should().Equal("Groceries", "Rent");
    }

    [Fact]
    public async Task Given_AnEmptyBudget_When_ExamplesAreAdded_Then_TheyAreSaved()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        await DoAsync(browser, "examples", new { });

        // Then
        (await GetAsync<AccountRow[]>(browser, "accounts")).Select(account => account.Name).Should().Equal("Everyday", "Savings");
    }

    [Fact]
    public async Task Given_TwoExampleBudgets_When_OneIsCleared_Then_OnlyItsEntriesAreGone()
    {
        // Given
        using var browser = await SignUpAsync();
        using var other = await SignUpAsync();
        await DoAsync(browser, "examples", new { });
        await DoAsync(other, "examples", new { });

        // When
        await DoAsync(browser, "examples/clear", new { });

        // Then
        (await CountEntriesAsync(browser) == 0, await CountEntriesAsync(other) > 0).Should().Be((true, true));
    }

    [Fact]
    public async Task Given_PayAndSpending_When_TheMonthIsReadLater_Then_TheSavedBudgetAddsUp()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 1000_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 2000_00, date = "2026-01-15", description = "Pay" });
        await DoAsync(browser, "budget/2026-01/assign", new { envelopeId = groceries, amount = 500_00 });
        await AddAsync(browser, "entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 430_00, date = "2026-01-20", description = "Shop" });

        // When
        var february = await GetAsync<BudgetRow>(browser, "budget/2026-02");

        // Then
        february.Should().BeEquivalentTo(new BudgetRow(2500_00, 2500_00, [new EnvelopeRow("Groceries", 70_00, 0, 0, 70_00, 70_00)]));
    }

    [Fact]
    public async Task Given_TwoEnvelopes_When_MoneyIsMovedAndTakenBack_Then_TheMonthShowsWhereItIs()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);
        var fun = await CreateEnvelopeAsync(browser, "Fun");
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await DoAsync(browser, "budget/2026-01/assign", new { envelopeId = groceries, amount = 60_00 });

        // When
        await DoAsync(browser, "budget/2026-01/move", new { fromEnvelopeId = groceries, toEnvelopeId = fun, amount = 25_00 });
        await DoAsync(browser, "budget/2026-01/take-back", new { envelopeId = groceries, amount = 5_00 });

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Should().BeEquivalentTo(new BudgetRow(
            45_00,
            45_00,
            [new EnvelopeRow("Fun", 0, 25_00, 0, 25_00, 25_00), new EnvelopeRow("Groceries", 0, 30_00, 0, 30_00, 30_00)]));
    }

    [Fact]
    public async Task Given_AnEnvelope_When_ANoteIsWritten_Then_ItIsSaved()
    {
        // Given
        using var browser = await SignUpAsync();
        var fun = await CreateEnvelopeAsync(browser, "Fun");

        // When
        await NoteAsync(browser, fun, "Cinema on Tuesdays");

        // Then
        (await GetAsync<NotedBudgetRow>(browser, "budget/2026-01")).Envelopes.Should().Equal(new NotedRow("Fun", "Cinema on Tuesdays"));
    }

    [Fact]
    public async Task Given_TwoEnvelopes_When_TheSecondIsPinned_Then_ItComesFirst()
    {
        // Given
        using var browser = await SignUpAsync();
        await CreateEnvelopeAsync(browser, "Fun");
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");

        // When
        await PinAsync(browser, groceries);

        // Then
        (await GetAsync<PinnedBudgetRow>(browser, "budget/2026-01")).Envelopes.Should().Equal(new PinnedRow("Groceries", true), new PinnedRow("Fun", false));
    }

    [Fact]
    public async Task Given_TwoEnvelopes_When_TheyAreGrouped_Then_BothShowTheSameGroup()
    {
        // Given
        using var browser = await SignUpAsync();
        var fun = await CreateEnvelopeAsync(browser, "Fun");
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");

        // When
        await GroupAsync(browser, fun, "Day to day");
        await GroupAsync(browser, groceries, "day to day");

        // Then
        (await GetAsync<GroupedBudgetRow>(browser, "budget/2026-01")).Envelopes.Should().Equal(new GroupedRow("Fun", "Day to day"), new GroupedRow("Groceries", "Day to day"));
    }

    [Fact]
    public async Task Given_TooLittleMoney_When_MoreIsAssigned_Then_TheAnswerSaysWhy()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");

        // When
        var answer = await SendForAnswerAsync(browser, "budget/2026-01/assign", new { envelopeId = groceries, amount = 100_01 });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "You don't have that much unassigned money."));
    }

    [Fact]
    public async Task Given_100Dollars_When_MoreIsSharedOut_Then_NoEnvelopeGetsAny()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        var fun = await CreateEnvelopeAsync(browser, "Fun");

        // When
        await SendForAnswerAsync(browser, "budget/2026-01/assign-many", new { envelopes = new[] { new { envelopeId = groceries, amount = 60_00 }, new { envelopeId = fun, amount = 60_00 } } });

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Unassigned.Should().Be(100_00);
    }

    [Fact]
    public async Task Given_100Dollars_When_ItIsSharedOut_Then_ItIsSaved()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        var fun = await CreateEnvelopeAsync(browser, "Fun");

        // When
        await DoAsync(browser, "budget/2026-01/assign-many", new { envelopes = new[] { new { envelopeId = groceries, amount = 60_00 }, new { envelopeId = fun, amount = 30_00 }, null } });

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Unassigned.Should().Be(10_00);
    }

    [Fact]
    public async Task Given_100Dollars_When_FiveRequestsEachAssign30AtOnce_Then_OnlyThreeSucceed()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");

        // When
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SendForStatusAsync(browser, "budget/2026-01/assign", new { envelopeId = groceries, amount = 30_00 })));

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Unassigned.Should().Be(10_00);
    }

    [Fact]
    public async Task Given_NewHouseholds_When_TheirFirstAccountsAreOpenedAtOnce_Then_AllAreSaved()
    {
        // Given
        var browsers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SignUpAsync()));

        // When
        await Task.WhenAll(browsers.SelectMany(browser => Enumerable.Range(1, 5).Select(number => OpenAccountAsync(browser, $"Account {number}", number))));

        // Then
        (await Task.WhenAll(browsers.Select(browser => GetAsync<AccountRow[]>(browser, "accounts")))).Should().OnlyContain(accounts => accounts.Length == 5);
    }

    [Fact]
    public async Task Given_OneHousehold_When_FortyRequestsArriveAtOnce_Then_AllAreSaved()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 40);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");

        // When
        await Task.WhenAll(Enumerable.Range(0, 40).Select(_ => DoAsync(browser, "budget/2026-01/assign", new { envelopeId = groceries, amount = 1 })));

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Unassigned.Should().Be(0);
    }

    [Theory]
    [InlineData("a\0b")]
    [InlineData("a\nb")]
    public async Task Given_ANameWithControlCharacters_When_Saved_Then_ItIsRefusedWithTheReason(string name)
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var answer = await SendForAnswerAsync(browser, "envelopes", new { name });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "The name can't contain line breaks or control characters."));
    }

    [Fact]
    public async Task Given_TwoHouseholds_When_OneListsAccounts_Then_ItNeverSeesTheOthers()
    {
        // Given
        using var neighbours = await SignUpAsync();
        await OpenAccountAsync(neighbours, "Private", 100_00);
        using var browser = await SignUpAsync();

        // When
        var accounts = await GetAsync<AccountRow[]>(browser, "accounts");

        // Then
        accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AnotherHouseholdsAccount_When_MoneyIsSentToIt_Then_ItIsRefused()
    {
        // Given
        using var neighbours = await SignUpAsync();
        var privateAccount = await OpenAccountAsync(neighbours, "Private", 100_00);
        using var browser = await SignUpAsync();

        // When
        var answer = await SendForAnswerAsync(browser, "entries/income", new { accountId = privateAccount, amount = 1, date = "2026-01-15", description = "" });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "That account doesn't exist or is closed."));
    }

    [Fact]
    public async Task Given_ARequestWithAMissingField_When_Sent_Then_ItIsABadRequest()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var status = await SendForStatusAsync(browser, "accounts", new { name = "Everyday" });

        // Then
        status.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("budget/2026-13")]
    [InlineData("budget/january")]
    [InlineData("entries/2026-1")]
    public async Task Given_SomethingThatIsNotAMonth_When_Requested_Then_ItIsABadRequest(string path)
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var status = await GetStatusAsync(browser, path);

        // Then
        status.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Given_ThingsPutAway_When_TheyAreBroughtBack_Then_TheyAreInUseAgain()
    {
        // Given
        using var browser = await SignUpAsync();
        var card = await OpenAccountAsync(browser, "Card", 0);
        var wedding = await CreateEnvelopeAsync(browser, "Wedding");
        await DoAsync(browser, $"accounts/{card}/close", new { });
        await DoAsync(browser, $"envelopes/{wedding}/archive", new { });

        // When
        await DoAsync(browser, $"accounts/{card}/reopen", new { });
        await DoAsync(browser, $"envelopes/{wedding}/restore", new { });

        // Then
        string.Join(", ", (await GetAsync<AccountRow[]>(browser, "accounts")).Select(account => account.Name)
            .Concat((await GetAsync<BudgetRow>(browser, "budget/2026-01")).Envelopes.Select(envelope => envelope.Name)))
            .Should().Be("Card, Wedding");
    }

    [Fact]
    public async Task Given_AnotherHouseholdsClosedAccount_When_SomebodyListsWhatIsPutAway_Then_TheyDoNotSeeIt()
    {
        // Given
        using var owner = await SignUpAsync();
        using var stranger = await SignUpAsync();
        var card = await OpenAccountAsync(owner, "Card", 0);
        await DoAsync(owner, $"accounts/{card}/close", new { });

        // When
        var putAway = await GetAsync<PutAwayRows>(stranger, "put-away");

        // Then
        putAway.Accounts.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AccountsAndEnvelopes_When_RenamedOrClosed_Then_ListsFollow()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 5_00);
        var old = await OpenAccountAsync(browser, "Old", 0);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        var unused = await CreateEnvelopeAsync(browser, "Unused");

        // When
        await RenameAsync(browser, $"accounts/{everyday}", "Bills");
        await DoAsync(browser, $"accounts/{old}/close", new { });
        await RenameAsync(browser, $"envelopes/{groceries}", "Food");
        await DoAsync(browser, $"envelopes/{unused}/archive", new { });

        // Then
        string.Join(", ", (await GetAsync<AccountRow[]>(browser, "accounts")).Select(account => account.Name)
            .Concat((await GetAsync<BudgetRow>(browser, "budget/2026-01")).Envelopes.Select(envelope => envelope.Name)))
            .Should().Be("Bills, Food");
    }

    [Fact]
    public async Task Given_AGoal_When_TheMonthIsFilled_Then_TheEnvelopeHasThatMuch()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await SetGoalAsync(browser, groceries, 30_00);

        // When
        await DoAsync(browser, "budget/2026-01/goals", new { });

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Should().BeEquivalentTo(
            new BudgetRow(70_00, 70_00, [new EnvelopeRow("Groceries", 0, 30_00, 0, 30_00, 30_00)]));
    }

    [Fact]
    public async Task Given_AGoalThreeHundredMonthsAhead_When_AMonthIsFilled_Then_TheEnvelopeGetsItsShare()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);
        var holiday = await CreateEnvelopeAsync(browser, "Holiday");
        await SetGoalAsync(browser, holiday, 300_00, by: "2050-12-31");

        // When
        await DoAsync(browser, "budget/2026-01/goals", new { });

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Should().BeEquivalentTo(
            new BudgetRow(99_00, 99_00, [new EnvelopeRow("Holiday", 0, 1_00, 0, 1_00, 1_00)]));
    }

    [Fact]
    public async Task Given_AnOverspentEnvelope_When_OverspendingIsCovered_Then_ItHoldsNothing()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await AddAsync(browser, "entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 20_00, date = "2026-01-10", description = "Shop" });

        // When
        await DoAsync(browser, "budget/2026-01/cover-overspending", new { });

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-01")).Should().BeEquivalentTo(
            new BudgetRow(80_00, 80_00, [new EnvelopeRow("Groceries", 0, 20_00, 20_00, 0, 0)]));
    }

    [Fact]
    public async Task Given_AFilledMonth_When_TheNextGetsTheSame_Then_ItsEnvelopesAreFilled()
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await DoAsync(browser, "budget/2026-01/assign", new { envelopeId = groceries, amount = 30_00 });

        // When
        await DoAsync(browser, "budget/2026-02/same-as-last-month", new { });

        // Then
        (await GetAsync<BudgetRow>(browser, "budget/2026-02")).Unassigned.Should().Be(40_00);
    }

    /// <summary>Counts the entries whose details mention pay, which the example money has every month.</summary>
    /// <param name="browser">The signed-in household.</param>
    private static async Task<int> CountEntriesAsync(HttpClient browser) =>
        (await GetAsync<EntryRow[]>(browser, "entries/find?text=pay")).Length;

    private sealed record NotedBudgetRow(NotedRow[] Envelopes);

    private sealed record NotedRow(string Name, string Note);

    private sealed record PinnedBudgetRow(PinnedRow[] Envelopes);

    private sealed record PinnedRow(string Name, bool IsPinned);

    private sealed record GroupedBudgetRow(GroupedRow[] Envelopes);

    private sealed record GroupedRow(string Name, string Group);
}
