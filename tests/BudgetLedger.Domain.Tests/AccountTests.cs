using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class AccountTests : LedgerTestBase
{
    [Fact]
    public void Given_NoAccounts_When_OneIsOpenedWithABalance_Then_ItHoldsThatBalance()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        ledger.OpenAccount(Everyday, "Everyday", Dollars(1000m), OpeningDay, Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(Dollars(1000m));
    }

    [Fact]
    public void Given_NoAccounts_When_OneIsOpened_Then_TheEventIsReadyToSaveWithATidyName()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        ledger.OpenAccount(Everyday, "  Everyday ", Dollars(1000m), OpeningDay, Today);

        // Then
        ledger.NewEvents.Should().Equal(new AccountOpened(Everyday, "Everyday", Dollars(1000m), OpeningDay));
    }

    [Fact]
    public void Given_ACreditCard_When_OpenedWithMoneyOwing_Then_TheDebtReducesUnassignedMoney()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 1000m)]);

        // When
        ledger.OpenAccount(Savings, "Credit card", Dollars(-300m), OpeningDay, Today);

        // Then
        ledger.Unassigned(January).Should().Be(Dollars(700m));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_ABlankName_When_AccountIsOpened_Then_ItIsRefused(string name)
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        var open = () => ledger.OpenAccount(Everyday, name, Dollars(0m), Today, Today);

        // Then
        open.Should().Throw<RefusedException>().WithMessage("The name can't be blank.");
    }

    [Fact]
    public void Given_ANameOverTheLimit_When_AccountIsOpened_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        var open = () => ledger.OpenAccount(Everyday, new string('a', 101), Dollars(0m), Today, Today);

        // Then
        open.Should().Throw<RefusedException>().WithMessage("The name can't be longer than 100 characters.");
    }

    [Fact]
    public void Given_ANameAtTheLimit_When_AccountIsOpened_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([]);
        var longestName = new string('a', 100);

        // When
        ledger.OpenAccount(Everyday, longestName, Dollars(0m), Today, Today);

        // Then
        ledger.Accounts.Should().Equal(new Account(Everyday, longestName, Today));
    }

    [Fact]
    public void Given_ANameAlreadyInUse_When_AnotherAccountTakesIt_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m)]);

        // When
        var open = () => ledger.OpenAccount(Savings, "EVERYDAY", Dollars(0m), Today, Today);

        // Then
        open.Should().Throw<RefusedException>().WithMessage("There is already one called EVERYDAY.");
    }

    [Fact]
    public void Given_AClosedAccount_When_Reopened_Then_ItIsOpenAgain()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new AccountClosed(Everyday)]);

        // When
        ledger.ReopenAccount(Everyday);

        // Then
        ledger.Accounts.Should().Equal(new Account(Everyday, "Everyday", OpeningDay));
    }

    [Fact]
    public void Given_AnOpenAccount_When_Reopened_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m)]);

        // When
        var reopen = () => ledger.ReopenAccount(Everyday);

        // Then
        reopen.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is open.");
    }

    [Fact]
    public void Given_AnUnknownAccount_When_Reopened_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        var reopen = () => ledger.ReopenAccount(Everyday);

        // Then
        reopen.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is open.");
    }

    [Fact]
    public void Given_AClosedAccountWhoseNameWasTaken_When_Reopened_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new AccountClosed(Everyday), new AccountOpened(Savings, "everyday", Money.Zero, OpeningDay)]);

        // When
        var reopen = () => ledger.ReopenAccount(Everyday);

        // Then
        reopen.Should().Throw<RefusedException>().WithMessage("There is already one called Everyday.");
    }

    [Fact]
    public void Given_AClosedAccount_When_AnotherTakesItsName_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new AccountClosed(Everyday)]);

        // When
        ledger.OpenAccount(Savings, "Everyday", Dollars(0m), Today, Today);

        // Then
        ledger.NewEvents.Should().ContainSingle();
    }

    [Fact]
    public void Given_ADateInTheFuture_When_AccountIsOpened_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        var open = () => ledger.OpenAccount(Everyday, "Everyday", Dollars(0m), Tomorrow, Today);

        // Then
        open.Should().Throw<RefusedException>().WithMessage("The date can't be in the future.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Given_ABalanceOneCentOverTheLimit_When_AccountIsOpened_Then_ItIsRefused(int sign)
    {
        // Given
        var ledger = Ledger.Replay([]);
        var tooLarge = new Money(sign * 100_000_000_001);

        // When
        var open = () => ledger.OpenAccount(Everyday, "Everyday", tooLarge, Today, Today);

        // Then
        open.Should().Throw<RefusedException>().WithMessage("That amount is too large.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Given_ABalanceAtTheLimit_When_AccountIsOpened_Then_ItIsAccepted(int sign)
    {
        // Given
        var ledger = Ledger.Replay([]);
        var largest = new Money(sign * 100_000_000_000);

        // When
        ledger.OpenAccount(Everyday, "Everyday", largest, Today, Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(largest);
    }

    [Fact]
    public void Given_AnAccount_When_Renamed_Then_OnlyItsNameChanges()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 50m)]);

        // When
        ledger.RenameAccount(Everyday, " Bills ");

        // Then
        ledger.Accounts.Should().Equal(new Account(Everyday, "Bills", OpeningDay));
    }

    [Fact]
    public void Given_AnAccount_When_OnlyTheCapitalsInItsNameChange_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 50m)]);

        // When
        ledger.RenameAccount(Everyday, "EVERYDAY");

        // Then
        ledger.NewEvents.Should().Equal(new AccountRenamed(Everyday, "EVERYDAY"));
    }

    [Fact]
    public void Given_AClosedAccount_When_Renamed_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new AccountClosed(Everyday)]);

        // When
        var rename = () => ledger.RenameAccount(Everyday, "Bills");

        // Then
        rename.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Fact]
    public void Given_AnEmptyAccount_When_Closed_Then_ItIsMarkedClosed()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m)]);

        // When
        ledger.CloseAccount(Everyday);

        // Then
        ledger.Accounts.Should().Equal(new Account(Everyday, "Everyday", OpeningDay, IsClosed: true));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Given_AnAccountThatIsNotAtZero_When_Closed_Then_ItIsRefused(long cents)
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, cents / 100m)]);

        // When
        var close = () => ledger.CloseAccount(Everyday);

        // Then
        close.Should().Throw<RefusedException>().WithMessage("Everyday can only be closed when its balance is $0.");
    }

    [Fact]
    public void Given_AnUnknownAccount_When_Closed_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m)]);

        // When
        var close = () => ledger.CloseAccount(Savings);

        // Then
        close.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Fact]
    public void Given_SeveralAccounts_When_Listed_Then_TheyAreInNameOrder()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Savings, 0m), Opened(Everyday, 0m)]);

        // When
        var names = ledger.Accounts.Select(account => account.Name);

        // Then
        names.Should().Equal("Everyday", "Savings");
    }
}
