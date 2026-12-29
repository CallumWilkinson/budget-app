using BudgetLedger.Application.Budgets;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

/// <summary>
/// A budget that starts from a bank's file, which doesn't say what was in the account.
/// </summary>
public sealed class StartBudgetTests : ApplicationTestBase
{
    private const string _file = """
        20/01/2026,-30.00,ALDI 45
        05/02/2026,-50.00,ALDI 45
        10/02/2026,+100.00,SALARY ACME
        """;

    [Fact]
    public async Task Given_ABankFile_When_TheBudgetIsRead_Then_ItAsksForTheBalanceAfterTheLastEntry()
    {
        // Given
        await SortFileAsync(_file);
        var account = (await ListAccountsAsync()).Single().Id;

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.StartFrom.Should().Be(new UnmatchedAccount(account, "Everyday", new(2026, 2, 10)));
    }

    [Fact]
    public async Task Given_ABankFile_When_TheBalanceIsGiven_Then_TheMoneyIsReadyToAssignAndNothingIsOverspent()
    {
        // Given
        await SortFileAsync(_file);
        var account = (await ListAccountsAsync()).Single().Id;

        // When
        await Accounts.StartFromAsync(Household, account, Money.FromDollars(740m), new(2026, 2, 10), CancellationToken.None);

        // Then
        (await GetMonthBudgetAsync(February)).Should().BeEquivalentTo(new
        {
            CanAssign = Money.FromDollars(740m),
            Envelopes = new[] { new { Name = "Groceries", CarriedOver = Money.Zero, Spent = Money.FromDollars(50m), Left = Money.Zero } },
            StartFrom = (UnmatchedAccount?)null,
        });
    }

    [Fact]
    public async Task Given_AStartedBudget_When_TheNextFileOverlaps_Then_OnlyItsNewLinesChangeTheBalance()
    {
        // Given
        await SortFileAsync(_file);
        var account = (await ListAccountsAsync()).Single().Id;
        await Accounts.StartFromAsync(Household, account, Money.FromDollars(740m), new(2026, 2, 10), CancellationToken.None);

        // When
        await SortFileAsync($"{_file}\n12/02/2026,-40.00,ALDI 45");

        // Then
        (await ListAccountsAsync()).Single().Balance.Should().Be(Money.FromDollars(700m));
    }

    [Fact]
    public async Task Given_ABankFileWithOnlyMoneyComingIn_When_TheBudgetIsRead_Then_ItStillAsks()
    {
        // Given
        await SortFileAsync("10/02/2026,+100.00,SALARY ACME", moneyOutIsPlus: false);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.StartFrom!.LastDay.Should().Be(new DateOnly(2026, 2, 10));
    }

    [Fact]
    public async Task Given_AnAccountMatchedWithTheBankFirst_When_TheBudgetIsRead_Then_ItStillAsksForTheBalanceAfterTheLastEntry()
    {
        // Given
        await SortFileAsync(_file);
        var account = (await ListAccountsAsync()).Single().Id;
        await Accounts.CorrectBalanceAsync(Household, account, Money.FromDollars(740m), CancellationToken.None);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.StartFrom!.LastDay.Should().Be(new DateOnly(2026, 2, 10));
    }

    [Fact]
    public async Task Given_AStartedBudgetThatWasMatchedWithTheBankFirst_When_TheNextFileComes_Then_ItsLinesCountOnce()
    {
        // Given
        await SortFileAsync(_file);
        var account = (await ListAccountsAsync()).Single().Id;
        await Accounts.CorrectBalanceAsync(Household, account, Money.FromDollars(700m), CancellationToken.None);
        await Accounts.StartFromAsync(Household, account, Money.FromDollars(740m), new(2026, 2, 10), CancellationToken.None);

        // When
        await SortFileAsync("12/02/2026,-40.00,ALDI 45");

        // Then
        (await ListAccountsAsync()).Single().Balance.Should().Be(Money.FromDollars(700m));
    }

    [Fact]
    public async Task Given_ANewerEntryInAnotherAccount_When_TheBudgetIsRead_Then_ItAsksAboutTheBankFilesOwnLastDay()
    {
        // Given
        await SortFileAsync(_file);
        var savings = await OpenAccountAsync("Savings", 500m);
        await SortFileAsync("14/02/2026,+5.00,INTEREST", savings, moneyOutIsPlus: false);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.StartFrom!.LastDay.Should().Be(new DateOnly(2026, 2, 10));
    }

    [Fact]
    public async Task Given_AnAccountOpenedByHandBefore2000_When_TheBudgetIsRead_Then_ItAsksForNothing()
    {
        // Given
        await Accounts.OpenAsync(Household, "Old savings", Money.FromDollars(500m), new(1995, 1, 1), CancellationToken.None);
        await SortFileAsync("05/02/2026,-50.00,ALDI 45", (await ListAccountsAsync()).Single().Id);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.StartFrom.Should().BeNull();
    }

    [Fact]
    public async Task Given_AnAccountAddedByHand_When_ItsEnvelopeIsOverspent_Then_ItAsksForNothing()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 500m);
        await SortFileAsync("05/02/2026,-50.00,ALDI 45", account);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.StartFrom.Should().BeNull();
    }

    [Fact]
    public async Task Given_AnAccountAddedByHand_When_TheBudgetIsStartedFromIt_Then_ItIsRefused()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 500m);
        await SortFileAsync("05/02/2026,-50.00,ALDI 45", account);

        // When
        var start = () => Accounts.StartFromAsync(Household, account, Money.FromDollars(740m), new(2026, 2, 5), CancellationToken.None);

        // Then
        await start.Should().ThrowAsync<RefusedException>().WithMessage("That account was opened with its balance.");
    }
}
