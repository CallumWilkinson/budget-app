using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class CorrectionTests : LedgerTestBase
{
    [Theory]
    [InlineData(80)]
    [InlineData(130)]
    [InlineData(-20)]
    public void Given_AnAccountWithAHundredDollars_When_TheBankSaysOtherwise_Then_ItMatchesTheBank(int actual)
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.CorrectBalance(Entry, Everyday, Dollars(actual), Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(Dollars(actual));
    }

    [Fact]
    public void Given_SpendingNobodyRecorded_When_TheBalanceIsCorrected_Then_TheDifferenceIsReadyToSave()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.CorrectBalance(Entry, Everyday, Dollars(80m), Today);

        // Then
        ledger.NewEvents.Should().Equal(new BalanceCorrected(Entry, Everyday, Dollars(-20m), Today));
    }

    [Fact]
    public void Given_ACorrectionToday_When_LastMonthIsRead_Then_ItsUnassignedMoneyIsUnchanged()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.CorrectBalance(Entry, Everyday, Dollars(80m), Today);

        // Then
        new[] { ledger.Unassigned(January), ledger.Unassigned(February) }.Should().Equal(Dollars(100m), Dollars(80m));
    }

    [Fact]
    public void Given_ACorrection_When_Undone_Then_TheOldBalanceIsBack()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), new BalanceCorrected(Entry, Everyday, Dollars(-20m), Today)]);

        // When
        ledger.UndoEntry(Entry);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(Dollars(100m));
    }

    [Fact]
    public void Given_ABalanceThatMatches_When_Corrected_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        var correct = () => ledger.CorrectBalance(Entry, Everyday, Dollars(100m), Today);

        // Then
        correct.Should().Throw<RefusedException>().WithMessage("Everyday already has that balance.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Given_ABalanceOneCentOverTheLimit_When_Corrected_Then_ItIsRefused(int sign)
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);
        var tooLarge = new Money(sign * 100_000_000_001);

        // When
        var correct = () => ledger.CorrectBalance(Entry, Everyday, tooLarge, Today);

        // Then
        correct.Should().Throw<RefusedException>().WithMessage("That amount is too large.");
    }

    [Fact]
    public void Given_AClosedAccount_When_Corrected_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new AccountClosed(Everyday)]);

        // When
        var correct = () => ledger.CorrectBalance(Entry, Everyday, Dollars(5m), Today);

        // Then
        correct.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Fact]
    public void Given_ACorrectionAlreadySaved_When_ItIsSavedAgain_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), new BalanceCorrected(Entry, Everyday, Dollars(-20m), Today)]);

        // When
        var correct = () => ledger.CorrectBalance(Entry, Everyday, Dollars(70m), Today);

        // Then
        correct.Should().Throw<RefusedException>().WithMessage("That was already saved.");
    }
}
