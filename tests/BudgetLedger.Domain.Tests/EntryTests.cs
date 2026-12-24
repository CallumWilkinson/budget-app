using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class EntryTests : LedgerTestBase
{
    private static readonly DateOnly PayDay = new(2026, 2, 5);

    [Fact]
    public void Given_AnAccount_When_PayArrives_Then_ItsBalanceRises()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.RecordIncome(Entry, Everyday, Dollars(2000m), PayDay, "Pay", Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(Dollars(2100m));
    }

    [Fact]
    public void Given_AnAccount_When_PayArrives_Then_TheMoneyCanBeAssigned()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.RecordIncome(Entry, Everyday, Dollars(2000m), PayDay, "Pay", Today);

        // Then
        ledger.CanAssign(February).Should().Be(Dollars(2100m));
    }

    [Fact]
    public void Given_AnAccount_When_PayArrives_Then_TheEventIsReadyToSaveWithATidyDescription()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.RecordIncome(Entry, Everyday, Dollars(2000m), PayDay, " Pay ", Today);

        // Then
        ledger.NewEvents.Should().Equal(new IncomeRecorded(Entry, Everyday, Dollars(2000m), PayDay, "Pay"));
    }

    [Fact]
    public void Given_AnEnvelope_When_MoneyIsSpent_Then_TheAccountFallsByTheSameAmount()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, February)]);

        // When
        ledger.RecordSpending(Entry, Everyday, Groceries, Dollars(25.50m), PayDay, "Shop", Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(Dollars(74.50m));
    }

    [Fact]
    public void Given_AnEnvelope_When_MoneyIsSpent_Then_TheEnvelopeFallsByTheSameAmount()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, February)]);

        // When
        ledger.RecordSpending(Entry, Everyday, Groceries, Dollars(25.50m), PayDay, "Shop", Today);

        // Then
        ledger.EnvelopeBalance(Groceries, February).Should().Be(Dollars(34.50m));
    }

    [Fact]
    public void Given_AnEnvelope_When_MoreIsSpentThanItHolds_Then_ItShowsAsOverspent()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 10m, February)]);

        // When
        ledger.RecordSpending(Entry, Everyday, Groceries, Dollars(40m), PayDay, "Shop", Today);

        // Then
        ledger.EnvelopeBalance(Groceries, February).Should().Be(Dollars(-30m));
    }

    [Fact]
    public void Given_SpentMoney_When_SomeIsRefunded_Then_TheAccountRisesByTheSameAmount()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Spent(Groceries, 40m, PayDay)]);

        // When
        ledger.RecordRefund(Entry, Everyday, Groceries, Dollars(15m), PayDay, "Returned", Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(Dollars(75m));
    }

    [Fact]
    public void Given_SpentMoney_When_SomeIsRefunded_Then_TheEnvelopesSpendingFalls()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Spent(Groceries, 40m, PayDay)]);

        // When
        ledger.RecordRefund(Entry, Everyday, Groceries, Dollars(15m), PayDay, "Returned", Today);

        // Then
        ledger.Spent(Groceries, February).Should().Be(Dollars(25m));
    }

    [Fact]
    public void Given_TwoAccounts_When_MoneyIsTransferred_Then_ItLeavesOneAndArrivesInTheOther()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Opened(Savings, 5m)]);

        // When
        ledger.RecordTransfer(Entry, Everyday, Savings, Dollars(30m), PayDay, "Save", Today);

        // Then
        new[] { ledger.AccountBalance(Everyday), ledger.AccountBalance(Savings) }.Should().Equal(Dollars(70m), Dollars(35m));
    }

    [Fact]
    public void Given_TwoAccounts_When_MoneyIsTransferred_Then_UnassignedMoneyStaysTheSame()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Opened(Savings, 5m)]);

        // When
        ledger.RecordTransfer(Entry, Everyday, Savings, Dollars(30m), PayDay, "Save", Today);

        // Then
        ledger.Unassigned(February).Should().Be(Dollars(105m));
    }

    [Fact]
    public void Given_OneAccount_When_MoneyIsTransferredToItself_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        var transfer = () => ledger.RecordTransfer(Entry, Everyday, Everyday, Dollars(30m), PayDay, "Save", Today);

        // Then
        transfer.Should().Throw<RefusedException>().WithMessage("Choose two different accounts.");
    }

    [Fact]
    public void Given_AClosedAccount_When_MoneyIsTransferredIntoIt_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Opened(Savings, 0m), new AccountClosed(Savings)]);

        // When
        var transfer = () => ledger.RecordTransfer(Entry, Everyday, Savings, Dollars(30m), PayDay, "Save", Today);

        // Then
        transfer.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_AnAmountThatIsNotPositive_When_Recorded_Then_ItIsRefused(long cents)
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        var record = () => ledger.RecordIncome(Entry, Everyday, new Money(cents), PayDay, "Pay", Today);

        // Then
        record.Should().Throw<RefusedException>().WithMessage("The amount must be more than $0.");
    }

    [Fact]
    public void Given_AnAmountOneCentOverTheLimit_When_Recorded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        var record = () => ledger.RecordIncome(Entry, Everyday, new Money(100_000_000_001), PayDay, "Pay", Today);

        // Then
        record.Should().Throw<RefusedException>().WithMessage("That amount is too large.");
    }

    [Fact]
    public void Given_AnAmountAtTheLimit_When_Recorded_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m)]);

        // When
        ledger.RecordIncome(Entry, Everyday, new Money(100_000_000_000), PayDay, "Pay", Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(new Money(100_000_000_000));
    }

    [Fact]
    public void Given_ADateInTheFuture_When_Recorded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        var record = () => ledger.RecordIncome(Entry, Everyday, Dollars(5m), Tomorrow, "Pay", Today);

        // Then
        record.Should().Throw<RefusedException>().WithMessage("The date can't be in the future.");
    }

    [Fact]
    public void Given_TodaysDate_When_Recorded_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.RecordIncome(Entry, Everyday, Dollars(5m), Today, "Pay", Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(Dollars(105m));
    }

    [Fact]
    public void Given_ADateBeforeTheAccountOpened_When_Recorded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);
        var dayBefore = new DateOnly(2025, 12, 31);

        // When
        var record = () => ledger.RecordIncome(Entry, Everyday, Dollars(5m), dayBefore, "Pay", Today);

        // Then
        record.Should().Throw<RefusedException>().WithMessage("The date can't be before Everyday was opened.");
    }

    [Fact]
    public void Given_TheDayTheAccountOpened_When_Recorded_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.RecordIncome(Entry, Everyday, Dollars(5m), OpeningDay, "Pay", Today);

        // Then
        ledger.AccountBalance(Everyday).Should().Be(Dollars(105m));
    }

    [Fact]
    public void Given_ADescriptionOverTheLimit_When_Recorded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        var record = () => ledger.RecordIncome(Entry, Everyday, Dollars(5m), PayDay, new string('a', 201), Today);

        // Then
        record.Should().Throw<RefusedException>().WithMessage("The description can't be longer than 200 characters.");
    }

    [Fact]
    public void Given_ADescriptionAtTheLimit_When_Recorded_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        ledger.RecordIncome(Entry, Everyday, Dollars(5m), PayDay, new string('a', 200), Today);

        // Then
        ledger.NewEvents.Should().ContainSingle();
    }

    [Fact]
    public void Given_ADescriptionWithALineBreak_When_Recorded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        var record = () => ledger.RecordIncome(Entry, Everyday, Dollars(5m), PayDay, "Pay\nday", Today);

        // Then
        record.Should().Throw<RefusedException>().WithMessage("The description can't contain line breaks or control characters.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_MoneyIsSpentFromIt_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var spend = () => ledger.RecordSpending(Entry, Everyday, Groceries, Dollars(5m), PayDay, "Shop", Today);

        // Then
        spend.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_AnAmountOfZero_When_Spent_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        var spend = () => ledger.RecordSpending(Entry, Everyday, Groceries, Money.Zero, PayDay, "Shop", Today);

        // Then
        spend.Should().Throw<RefusedException>().WithMessage("The amount must be more than $0.");
    }

    [Fact]
    public void Given_AnAmountOfZero_When_Refunded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        var refund = () => ledger.RecordRefund(Entry, Everyday, Groceries, Money.Zero, PayDay, "Shop", Today);

        // Then
        refund.Should().Throw<RefusedException>().WithMessage("The amount must be more than $0.");
    }

    [Fact]
    public void Given_AnUnknownEnvelope_When_MoneyIsRefundedToIt_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);

        // When
        var refund = () => ledger.RecordRefund(Entry, Everyday, Groceries, Dollars(5m), PayDay, "Shop", Today);

        // Then
        refund.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Theory]
    [MemberData(nameof(EachKindOfEntry))]
    public void Given_AnyKindOfEntry_When_Undone_Then_EveryBalanceIsAsItWasBefore(LedgerEvent entry)
    {
        // Given
        LedgerEvent[] before = [Opened(Everyday, 100m), Opened(Savings, 5m), Created(Groceries), Assigned(Groceries, 60m, February), Spent(Groceries, 1m, PayDay)];
        var ledger = Ledger.Replay([.. before, entry]);

        // When
        ledger.UndoEntry(Entry);

        // Then
        Balances(ledger).Should().Equal(Balances(Ledger.Replay(before)));
    }

    public static TheoryData<LedgerEvent> EachKindOfEntry() => new(
        new IncomeRecorded(Entry, Everyday, Dollars(7m), PayDay, ""),
        new SpendingRecorded(Entry, Everyday, Groceries, Dollars(7m), PayDay, ""),
        new RefundRecorded(Entry, Everyday, Groceries, Dollars(7m), PayDay, ""),
        new TransferRecorded(Entry, Everyday, Savings, Dollars(7m), PayDay, ""));

    [Fact]
    public void Given_AnUndoneEntry_When_UndoneAgain_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), new IncomeRecorded(Entry, Everyday, Dollars(7m), PayDay, ""), new EntryUndone(Entry)]);

        // When
        var undo = () => ledger.UndoEntry(Entry);

        // Then
        undo.Should().Throw<RefusedException>().WithMessage("That entry doesn't exist or was already undone.");
    }

    [Fact]
    public void Given_AnEntryInAnAccountClosedSince_When_Undone_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, -7m), new IncomeRecorded(Entry, Everyday, Dollars(7m), PayDay, ""), new AccountClosed(Everyday)]);

        // When
        var undo = () => ledger.UndoEntry(Entry);

        // Then
        undo.Should().Throw<RefusedException>().WithMessage("That entry can't change any more, because its account is closed or its envelope is archived.");
    }

    [Fact]
    public void Given_AnEntryInAnEnvelopeArchivedSince_When_Undone_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay(
        [
            Opened(Everyday, 100m),
            Created(Groceries),
            Assigned(Groceries, 7m, February),
            new SpendingRecorded(Entry, Everyday, Groceries, Dollars(7m), PayDay, ""),
            new EnvelopeArchived(Groceries),
        ]);

        // When
        var undo = () => ledger.UndoEntry(Entry);

        // Then
        undo.Should().Throw<RefusedException>().WithMessage("That entry can't change any more, because its account is closed or its envelope is archived.");
    }

    private static Money[] Balances(Ledger ledger) =>
        [ledger.AccountBalance(Everyday), ledger.AccountBalance(Savings), ledger.EnvelopeBalance(Groceries, February), ledger.Unassigned(February)];

    [Fact]
    public void Given_AnEntry_When_RecordedAgainWithTheSameId_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m)]);
        ledger.RecordIncome(Entry, Everyday, Dollars(2000m), PayDay, "Pay", Today);

        // When
        var again = () => ledger.RecordIncome(Entry, Everyday, Dollars(2000m), PayDay, "Pay", Today);

        // Then
        again.Should().Throw<RefusedException>().WithMessage("That was already saved.");
    }
}
