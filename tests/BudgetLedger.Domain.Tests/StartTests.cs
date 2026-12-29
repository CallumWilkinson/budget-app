using System.Globalization;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

/// <summary>
/// Starting a budget from an account whose entries came from the bank without a balance.
/// </summary>
public sealed class StartTests : LedgerTestBase
{
    [Fact]
    public void Given_TwoMonthsFromABankFile_When_TheBalanceAfterThemIsGiven_Then_WhatWasThereBeforeIsAddedAndEachMonthIsCovered()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Created(Fun), Paid(100m, new(2026, 1, 10)), Spent(Groceries, 30m, new(2026, 1, 5)), Spent(Groceries, 20m, February), Spent(Fun, 5m, February)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(245m), ledger.LastDay(Everyday), Today);

        // Then
        ledger.NewEvents.Should().Equal(
            new BalanceCorrected(Entry, Everyday, Dollars(200m), new(2026, 1, 4)),
            new MoneyAssigned(Groceries, January, Dollars(30m)),
            new MoneyAssigned(Fun, February, Dollars(5m)),
            new MoneyAssigned(Groceries, February, Dollars(20m)));
    }

    [Fact]
    public void Given_ABankFile_When_TheBudgetIsStarted_Then_EverythingInTheAccountIsReadyToAssign()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Spent(Groceries, 30m, new(2026, 1, 5)), Spent(Groceries, 20m, February)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(500m), ledger.LastDay(Everyday), Today);

        // Then
        new[] { ledger.CanAssign(January), ledger.CanAssign(February), ledger.AccountBalance(Everyday) }.Should().Equal(Dollars(500m), Dollars(500m), Dollars(500m));
    }

    [Fact]
    public void Given_AnAccountThatHeldNothingBefore_When_TheBudgetIsStarted_Then_OnlyTheSpendingIsCovered()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Paid(100m, February), Spent(Groceries, 30m, February)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(70m), ledger.LastDay(Everyday), Today);

        // Then
        ledger.NewEvents.Should().Equal(new BalanceCorrected(Entry, Everyday, Dollars(0m), new(2026, 1, 31)), new MoneyAssigned(Groceries, February, Dollars(30m)));
    }

    [Fact]
    public void Given_AnAccountThatHeldNothingBefore_When_TheBudgetIsStarted_Then_ItDoesNotAskAgain()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Spent(Groceries, 30m, February)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(-30m), ledger.LastDay(Everyday), Today);

        // Then
        ledger.IsStarted(Everyday).Should().BeTrue();
    }

    [Fact]
    public void Given_AnArchivedEnvelopeThatWasOverspentInJanuary_When_TheBudgetIsStarted_Then_TheOthersAreCovered()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Created(Fun), Spent(Fun, 50m, January), Assigned(Fun, 50m, February), new EnvelopeArchived(Fun), Spent(Groceries, 30m, February)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(70m), ledger.LastDay(Everyday), Today);

        // Then
        ledger.NewEvents.Should().Equal(new BalanceCorrected(Entry, Everyday, Dollars(150m), new(2025, 12, 31)), new MoneyAssigned(Groceries, February, Dollars(30m)));
    }

    [Fact]
    public void Given_JanuarysSpendingPartlyCoveredInFebruary_When_TheBudgetIsStarted_Then_OnlyTheRestIsCovered()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Paid(1000m, January), Spent(Groceries, 60m, January), Assigned(Groceries, 50m, February)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(500m), ledger.LastDay(Everyday), Today);

        // Then
        new[] { ledger.EnvelopeBalance(Groceries, February), ledger.CanAssign(February) }.Should().Equal(Dollars(0m), Dollars(500m));
    }

    [Fact]
    public void Given_MoneyForNextMonthInAnOverspentEnvelope_When_TheBudgetIsStarted_Then_ThisMonthIsStillCovered()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Paid(1000m, February), Spent(Groceries, 60m, February), Assigned(Groceries, 50m, March)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(500m), ledger.LastDay(Everyday), Today);

        // Then
        new[] { ledger.EnvelopeBalance(Groceries, February), ledger.EnvelopeBalance(Groceries, March) }.Should().Equal(Dollars(0m), Dollars(50m));
    }

    [Fact]
    public void Given_ACorrectionAfterTheFirstEntry_When_TheBudgetIsStarted_Then_TheBalanceBeforeTheFirstEntryReplacesIt()
    {
        // Given
        var earlier = Guid.NewGuid();
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Opened(Savings, 0m), new BalanceCorrected(Guid.NewGuid(), Savings, Dollars(9m), Today), Paid(100m, February), new BalanceCorrected(earlier, Everyday, Dollars(5m), Today)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(107m), ledger.LastDay(Everyday), Today);

        // Then
        ledger.NewEvents.Should().Equal(new EntryUndone(earlier), new BalanceCorrected(Entry, Everyday, Dollars(7m), new(2026, 1, 31)));
    }

    [Theory]
    [InlineData("2026-01-31", true)]
    [InlineData("2026-02-01", false)]
    public void Given_AFirstEntryOnTheFirstOfFebruary_When_TheBalanceIsCorrected_Then_OnlyADayBeforeItStartsTheAccount(string day, bool isStarted)
    {
        // Given
        var correction = new BalanceCorrected(Entry, Everyday, Dollars(5m), DateOnly.Parse(day, CultureInfo.InvariantCulture));

        // When
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Paid(100m, February), Paid(100m, Today), correction]);

        // Then
        ledger.IsStarted(Everyday).Should().Be(isStarted);
    }

    [Fact]
    public void Given_ACardThatOwesPartOfWhatWasSpent_When_TheBudgetIsStarted_Then_OnlyWhatIsOwedStaysOverspent()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Created(Fun), Paid(60m, February), Spent(Fun, 50m, February), Spent(Groceries, 50m, February)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(-40m), ledger.LastDay(Everyday), Today);

        // Then
        new[] { ledger.EnvelopeBalance(Fun, February), ledger.EnvelopeBalance(Groceries, February), ledger.CanAssign(February) }.Should().Equal(Dollars(0m), Dollars(-40m), Dollars(0m));
    }

    [Fact]
    public void Given_ACardThatOwesMoreThanWasSpent_When_TheBudgetIsStarted_Then_NothingIsCovered()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Spent(Groceries, 50m, February)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(-300m), ledger.LastDay(Everyday), Today);

        // Then
        ledger.NewEvents.Should().Equal(new BalanceCorrected(Entry, Everyday, Dollars(-250m), new(2026, 1, 31)));
    }

    [Fact]
    public void Given_MoneyAlreadyAssignedToANextMonth_When_TheBudgetIsStarted_Then_NoMonthAfterThisOneIsCovered()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Created(Fun), Paid(100m, February), Spent(Groceries, 30m, February), Assigned(Fun, 5m, March)]);

        // When
        ledger.StartFrom(Entry, Everyday, Dollars(70m), ledger.LastDay(Everyday), Today);

        // Then
        ledger.NewEvents.OfType<MoneyAssigned>().Should().Equal(new MoneyAssigned(Groceries, February, Dollars(30m)));
    }

    [Fact]
    public void Given_AnAccountThatWasStarted_When_TheBudgetIsStarted_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Paid(100m, February), new BalanceCorrected(Guid.NewGuid(), Everyday, Dollars(5m), January)]);

        // When
        var start = () => ledger.StartFrom(Entry, Everyday, Dollars(70m), ledger.LastDay(Everyday), Today);

        // Then
        start.Should().Throw<RefusedException>().WithMessage("Everyday already has its balance.");
    }

    [Fact]
    public void Given_AnEntryAddedSinceTheDayWasShown_When_TheBudgetIsStarted_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Paid(100m, new(2026, 2, 10)), Paid(5m, new(2026, 2, 12)), Paid(7m, new(2026, 2, 11))]);

        // When
        var start = () => ledger.StartFrom(Entry, Everyday, Dollars(70m), new(2026, 2, 10), Today);

        // Then
        start.Should().Throw<RefusedException>().WithMessage("Everyday has changed since. Check which day the balance is for.");
    }

    [Fact]
    public void Given_TwoAccounts_When_OneIsLookedAt_Then_ItsLastDayIsThatOfItsOwnNewestEntry()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Opened(Savings, 0m), Paid(100m, new(2026, 2, 10)), Paid(5m, new(2026, 2, 9)), new BalanceCorrected(Entry, Savings, Dollars(9m), Today)]);

        // When
        var day = ledger.LastDay(Everyday);

        // Then
        day.Should().Be(new DateOnly(2026, 2, 10));
    }

    [Fact]
    public void Given_AStartedBudget_When_ItsCorrectionIsUndone_Then_ItIsNotStarted()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Paid(100m, February), new BalanceCorrected(Entry, Everyday, Dollars(5m), January)]);

        // When
        ledger.UndoEntry(Entry);

        // Then
        ledger.IsStarted(Everyday).Should().BeFalse();
    }

    [Fact]
    public void Given_AnAccountWithoutEntries_When_TheBudgetIsStarted_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m)]);

        // When
        var start = () => ledger.StartFrom(Entry, Everyday, Dollars(70m), ledger.LastDay(Everyday), Today);

        // Then
        start.Should().Throw<RefusedException>().WithMessage("Everyday has no entries yet.");
    }

    [Fact]
    public void Given_AClosedAccount_When_TheBudgetIsStarted_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new AccountClosed(Everyday)]);

        // When
        var start = () => ledger.StartFrom(Entry, Everyday, Dollars(70m), ledger.LastDay(Everyday), Today);

        // Then
        start.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Fact]
    public void Given_ABalanceOverTheLimit_When_TheBudgetIsStarted_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Paid(100m, February)]);

        // When
        var start = () => ledger.StartFrom(Entry, Everyday, new Money(100_000_000_001), ledger.LastDay(Everyday), Today);

        // Then
        start.Should().Throw<RefusedException>().WithMessage("That amount is too large.");
    }

    [Fact]
    public void Given_AnEntryAlreadySaved_When_TheBudgetIsStartedWithItsId_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new IncomeRecorded(Entry, Everyday, Dollars(100m), February, "Pay")]);

        // When
        var start = () => ledger.StartFrom(Entry, Everyday, Dollars(70m), ledger.LastDay(Everyday), Today);

        // Then
        start.Should().Throw<RefusedException>().WithMessage("That was already saved.");
    }
}
