using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class BillTests : LedgerTestBase
{
    private const string _outsideAYear = "The date must be within a year from today.";
    private const string _alreadyStopped = "That one was already stopped.";

    [Theory]
    [InlineData(BillFrequency.Weekly, "2026-02-14")]
    [InlineData(BillFrequency.Fortnightly, "2026-02-28")]
    [InlineData(BillFrequency.Monthly, "2026-03-31")]
    [InlineData(BillFrequency.Quarterly, "2026-07-31")]
    [InlineData(BillFrequency.Yearly, "2028-01-31")]
    public void Given_ABillForThe31st_When_ItWasPaidAndSkipped_Then_ItIsDueTwoTimesLater(BillFrequency every, string expected)
    {
        // Given
        var first = new DateOnly(2026, 1, 31);

        // When
        var ledger = Ledger.Replay([Bill(first, every), new BillPaid(RentBill, Entry, Dollars(500m)), new BillSkipped(RentBill)]);

        // Then
        ledger.Bills.Single().Due.Should().Be(DateOnly.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Given_AFrequencyFromANewerVersion_When_ItsDateIsAsked_Then_ItIsNotGuessed()
    {
        // Given
        var bill = new Bill(RentBill, "Rent", Everyday, Groceries, Dollars(1m), January, (BillFrequency)9);

        // When
        var due = () => bill.Due;

        // Then
        due.Should().Throw<NotSupportedException>().WithMessage("Unknown frequency 9.");
    }

    [Theory]
    [InlineData("2026-02-28", 0)]
    [InlineData("2026-03-01", 1)]
    [InlineData("2026-03-28", 4)]
    [InlineData("2026-03-29", 5)]
    public void Given_AWeeklyBillDueOnTheFirstOfMarch_When_AskedHowOftenItIsStillDue_Then_TheLastDayCounts(string last, int expected)
    {
        // Given
        var ledger = Ledger.Replay([Bill(new DateOnly(2026, 2, 22), BillFrequency.Weekly), new BillSkipped(RentBill)]);

        // When
        var times = ledger.Bills.Single().TimesDueBy(DateOnly.Parse(last, System.Globalization.CultureInfo.InvariantCulture));

        // Then
        times.Should().Be(expected);
    }

    [Fact]
    public void Given_ABillForThe31stThatWasPaidOnce_When_AskedWhenItIsStillDue_Then_EveryLaterDateUpToTheLastDayCounts()
    {
        // Given
        var ledger = Ledger.Replay([Bill(new DateOnly(2026, 1, 31), BillFrequency.Monthly), new BillSkipped(RentBill)]);

        // When
        var dates = ledger.Bills.Single().DatesDueBy(new DateOnly(2026, 4, 30));

        // Then
        dates.Should().Equal(new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30));
    }

    [Fact]
    public void Given_SeveralBills_When_Listed_Then_TheOneDueNextIsFirstAndNamesBreakTies()
    {
        // Given
        LedgerEvent[] added =
        [
            Bill(February, BillFrequency.Monthly) with { BillId = Guid.NewGuid(), Name = "water" },
            Bill(February, BillFrequency.Monthly) with { BillId = Guid.NewGuid(), Name = "Phone" },
            Bill(January, BillFrequency.Monthly) with { BillId = Guid.NewGuid(), Name = "Zoo" },
        ];

        // When
        var ledger = Ledger.Replay(added);

        // Then
        ledger.Bills.Select(bill => bill.Name).Should().Equal("Zoo", "Phone", "water");
    }

    [Theory]
    [InlineData("2025-02-20")]
    [InlineData("2027-02-20")]
    public void Given_ADateWithinAYear_When_ABillIsAdded_Then_ItIsRecorded(string date)
    {
        // Given
        var firstDue = DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture);
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries)]);

        // When
        ledger.AddBill(new Bill(RentBill, " Rent ", Everyday, Groceries, Dollars(500m), firstDue, BillFrequency.Monthly), Today);

        // Then
        ledger.NewEvents.Should().Equal(new BillAdded(RentBill, "Rent", Everyday, Groceries, Dollars(500m), firstDue, BillFrequency.Monthly));
    }

    [Theory]
    [InlineData("Water", 1, "2025-02-19", _outsideAYear)]
    [InlineData("Water", 1, "2027-02-21", _outsideAYear)]
    [InlineData("Water", 0, "2026-03-01", "The amount must be more than $0.")]
    [InlineData("", 1, "2026-03-01", "The name can't be blank.")]
    [InlineData("rent", 1, "2026-03-01", "There is already one called rent.")]
    public void Given_ABill_When_AnImpossibleOneIsAdded_Then_ItIsRefused(string name, int cents, string date, string reason)
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Bill(January, BillFrequency.Monthly)]);

        // When
        var add = () => ledger.AddBill(new Bill(Guid.NewGuid(), name, Everyday, Groceries, new Money(cents), DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture), BillFrequency.Monthly), Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage(reason);
    }

    [Fact]
    public void Given_AFrequencyThatDoesNotExist_When_ABillIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries)]);

        // When
        var add = () => ledger.AddBill(new Bill(RentBill, "Rent", Everyday, Groceries, Dollars(1m), March, (BillFrequency)5), Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("Choose how often the bill comes.");
    }

    [Fact]
    public void Given_AClosedAccount_When_ABillIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new AccountClosed(Everyday), Created(Groceries)]);

        // When
        var add = () => ledger.AddBill(new Bill(RentBill, "Rent", Everyday, Groceries, Dollars(1m), March, BillFrequency.Monthly), Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_ABillIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var add = () => ledger.AddBill(new Bill(RentBill, "Rent", Everyday, Groceries, Dollars(1m), March, BillFrequency.Monthly), Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_APaidBill_When_ItIsChanged_Then_ItStartsAgainFromItsNewDate()
    {
        // Given
        var ledger = LedgerWithRentDue(February, new BillPaid(RentBill, Entry, Dollars(500m)), Created(Fun));
        var changed = new Bill(RentBill, "Rent", Everyday, Fun, Dollars(550m), new DateOnly(2026, 3, 5), BillFrequency.Fortnightly);

        // When
        ledger.ChangeBill(changed with { Name = " Rent " }, March, Today);

        // Then
        ledger.Bills.Should().Equal(changed);
    }

    [Fact]
    public void Given_ABillForThe31st_When_ItsAmountIsChangedInFebruary_Then_ItIsStillDueOnThe31stInMarch()
    {
        // Given
        var ledger = LedgerWithRentDue(new DateOnly(2026, 1, 31), new BillSkipped(RentBill));
        var endOfFebruary = new DateOnly(2026, 2, 28);

        // When
        ledger.ChangeBill(new Bill(RentBill, "Rent", Everyday, Groceries, Dollars(550m), endOfFebruary, BillFrequency.Monthly), endOfFebruary, Today);
        ledger.SkipBill(RentBill, endOfFebruary, Today);

        // Then
        ledger.Bills.Single().Due.Should().Be(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public void Given_ABill_When_OnlyHowOftenItComesIsChanged_Then_ItCountsFromItsNextDate()
    {
        // Given
        var ledger = LedgerWithRentDue(January, new BillSkipped(RentBill));

        // When
        ledger.ChangeBill(new Bill(RentBill, "Rent", Everyday, Groceries, Dollars(500m), February, BillFrequency.Weekly), February, Today);

        // Then
        ledger.Bills.Single().Due.Should().Be(February);
    }

    [Fact]
    public void Given_ABillThatIsVeryLate_When_OnlyItsNameIsChanged_Then_ItsDateIsKept()
    {
        // Given
        var due = new DateOnly(2024, 1, 1);
        var ledger = LedgerWithRentDue(due);

        // When
        ledger.ChangeBill(new Bill(RentBill, "Home", Everyday, Groceries, Dollars(500m), due, BillFrequency.Monthly), due, Today);

        // Then
        ledger.NewEvents.Should().Equal(new BillChanged(RentBill, "Home", Everyday, Groceries, Dollars(500m), due, BillFrequency.Monthly));
    }

    [Theory]
    [InlineData("2026-02-01", "2027-02-21", _outsideAYear)]
    [InlineData("2026-01-01", "2026-02-02", "That one was already recorded, skipped or changed.")]
    public void Given_ABillDueInFebruary_When_ItIsChangedToAnImpossibleDateOrFromAnOldPage_Then_ItIsRefused(string due, string next, string reason)
    {
        // Given
        var ledger = LedgerWithRentDue(February);
        var changed = new Bill(RentBill, "Rent", Everyday, Groceries, Dollars(500m), DateOnly.Parse(next, System.Globalization.CultureInfo.InvariantCulture), BillFrequency.Monthly);

        // When
        var change = () => ledger.ChangeBill(changed, DateOnly.Parse(due, System.Globalization.CultureInfo.InvariantCulture), Today);

        // Then
        change.Should().Throw<RefusedException>().WithMessage(reason);
    }

    [Fact]
    public void Given_ABill_When_ItIsChangedToCostNothing_Then_ItIsRefused()
    {
        // Given
        var ledger = LedgerWithRentDue(February);

        // When
        var change = () => ledger.ChangeBill(new Bill(RentBill, "Rent", Everyday, Groceries, Money.Zero, February, BillFrequency.Monthly), February, Today);

        // Then
        change.Should().Throw<RefusedException>().WithMessage("The amount must be more than $0.");
    }

    [Fact]
    public void Given_ABill_When_ItIsPaid_Then_TheSpendingIsRecordedWithItsName()
    {
        // Given
        var ledger = LedgerWithRentDue(February);

        // When
        ledger.PayBill(Entry, RentBill, February, Dollars(520m), new DateOnly(2026, 2, 3), Today);

        // Then
        ledger.NewEvents.Should().Equal(
            new SpendingRecorded(Entry, Everyday, Groceries, Dollars(520m), new DateOnly(2026, 2, 3), "Rent"),
            new BillPaid(RentBill, Entry, Dollars(520m)));
    }

    [Fact]
    public void Given_RegularPay_When_ItComesIn_Then_TheIncomeIsRecordedWithItsName()
    {
        // Given
        var pay = Bill(February, BillFrequency.Fortnightly) with { Name = "Pay", EnvelopeId = null };
        var ledger = Ledger.Replay([Opened(Everyday, 0m), pay]);

        // When
        ledger.PayBill(Entry, RentBill, February, Dollars(520m), new DateOnly(2026, 2, 3), Today);

        // Then
        ledger.NewEvents.Should().Equal(
            new IncomeRecorded(Entry, Everyday, Dollars(520m), new DateOnly(2026, 2, 3), "Pay"),
            new BillPaid(RentBill, Entry, Dollars(520m)));
    }

    [Fact]
    public void Given_NoEnvelopes_When_RegularPayIsAdded_Then_ItIsRecorded()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m)]);

        // When
        ledger.AddBill(new Bill(RentBill, "Pay", Everyday, null, Dollars(500m), March, BillFrequency.Weekly), Today);

        // Then
        ledger.NewEvents.Should().Equal(new BillAdded(RentBill, "Pay", Everyday, null, Dollars(500m), March, BillFrequency.Weekly));
    }

    [Fact]
    public void Given_ABillThatCostMore_When_ItIsPaid_Then_TheNextOneIsExpectedToCostTheSame()
    {
        // Given
        var ledger = LedgerWithRentDue(February);

        // When
        ledger.PayBill(Entry, RentBill, February, Dollars(520m), February, Today);

        // Then
        ledger.Bills.Should().Equal(new Bill(RentBill, "Rent", Everyday, Groceries, Dollars(520m), February, BillFrequency.Monthly, Settled: 1));
    }

    [Fact]
    public void Given_APaidBill_When_TheSameDateIsPaidAgain_Then_NothingIsRecorded()
    {
        // Given
        var ledger = LedgerWithRentDue(February, new BillPaid(RentBill, Entry, Dollars(500m)));

        // When
        var pay = () => ledger.PayBill(Guid.NewGuid(), RentBill, February, Dollars(500m), February, Today);

        // Then
        pay.Should().Throw<RefusedException>().WithMessage("That one was already recorded, skipped or changed.");
    }

    [Fact]
    public void Given_ABill_When_ItIsSkipped_Then_OnlyItsDateMovesOn()
    {
        // Given
        var ledger = LedgerWithRentDue(February);

        // When
        ledger.SkipBill(RentBill, February, Today);

        // Then
        ledger.NewEvents.Should().Equal(new BillSkipped(RentBill));
    }

    [Fact]
    public void Given_ABillDueInExactlyAYear_When_ItIsSkipped_Then_ItMovesOn()
    {
        // Given
        var due = new DateOnly(2027, 2, 20);
        var ledger = LedgerWithRentDue(due);

        // When
        ledger.SkipBill(RentBill, due, Today);

        // Then
        ledger.Bills.Single().Due.Should().Be(new DateOnly(2027, 3, 20));
    }

    [Fact]
    public void Given_ABillDueInMoreThanAYear_When_ItIsSkipped_Then_ItIsRefused()
    {
        // Given
        var due = new DateOnly(2027, 2, 21);
        var ledger = LedgerWithRentDue(due);

        // When
        var skip = () => ledger.SkipBill(RentBill, due, Today);

        // Then
        skip.Should().Throw<RefusedException>().WithMessage("That one isn't due for more than a year.");
    }

    [Fact]
    public void Given_ABill_When_ItIsStopped_Then_ItIsGone()
    {
        // Given
        var ledger = LedgerWithRentDue(February);

        // When
        ledger.StopBill(RentBill);

        // Then
        ledger.Bills.Should().BeEmpty();
    }

    [Fact]
    public void Given_AStoppedBill_When_ItIsStoppedAgain_Then_ItIsRefused()
    {
        // Given
        var ledger = LedgerWithRentDue(February, new BillStopped(RentBill));

        // When
        var stop = () => ledger.StopBill(RentBill);

        // Then
        stop.Should().Throw<RefusedException>().WithMessage(_alreadyStopped);
    }

    [Fact]
    public void Given_AStoppedBill_When_ItIsPaid_Then_ItIsRefused()
    {
        // Given
        var ledger = LedgerWithRentDue(February, new BillStopped(RentBill));

        // When
        var pay = () => ledger.PayBill(Entry, RentBill, February, Dollars(500m), February, Today);

        // Then
        pay.Should().Throw<RefusedException>().WithMessage(_alreadyStopped);
    }

    private static Ledger LedgerWithRentDue(DateOnly due, params LedgerEvent[] later) =>
        Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), Bill(due, BillFrequency.Monthly), .. later]);

    [Fact]
    public void Given_ARegularTransfer_When_ItIsMade_Then_TheMoneyMovesBetweenTheAccounts()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 1000m), Opened(Savings, 0m)]);
        ledger.AddBill(MonthlySaving(), Today);

        // When
        ledger.PayBill(Entry, RentBill, February, Dollars(250m), Today, Today);

        // Then
        ledger.NewEvents.Should().Equal(
            new BillAdded(RentBill, "Save", Everyday, null, Dollars(200m), February, BillFrequency.Monthly, Savings),
            new TransferRecorded(Entry, Everyday, Savings, Dollars(250m), Today, "Save"),
            new BillPaid(RentBill, Entry, Dollars(250m)));
    }

    [Fact]
    public void Given_ABill_When_ItBecomesATransfer_Then_ItKeepsWhereItGoes()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 1000m), Opened(Savings, 0m), Created(Groceries), Bill(February, BillFrequency.Monthly)]);

        // When
        ledger.ChangeBill(MonthlySaving(), February, Today);

        // Then
        ledger.Bills.Should().Equal(MonthlySaving());
    }

    [Fact]
    public void Given_ATransferToTheSameAccount_When_ItIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 1000m)]);

        // When
        var add = () => ledger.AddBill(MonthlySaving() with { ToAccountId = Everyday }, Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("Choose two different accounts.");
    }

    [Fact]
    public void Given_ATransferToAClosedAccount_When_ItIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 1000m), Opened(Savings, 0m), new AccountClosed(Savings)]);

        // When
        var add = () => ledger.AddBill(MonthlySaving(), Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Fact]
    public void Given_ATransferBetweenAccounts_When_EachOfThemCloses_Then_ItCanOnlyBePaidWhileBothAreOpen()
    {
        // Given
        AccountOpened[] accounts = [Opened(Everyday, 0m), Opened(Savings, 0m), Opened(Groceries, 0m)];

        // When
        var canBePaid = new[] { Groceries, Everyday, Savings }
            .Select(closed => Ledger.Replay([.. accounts, new AccountClosed(closed)]).HasOpenAccounts(MonthlySaving()));

        // Then
        canBePaid.Should().Equal(true, false, false);
    }

    [Fact]
    public void Given_ATransferWithAnEnvelope_When_ItIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 1000m), Opened(Savings, 0m), Created(Groceries)]);

        // When
        var add = () => ledger.AddBill(MonthlySaving() with { EnvelopeId = Groceries }, Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("A transfer between your accounts doesn't use an envelope.");
    }

    [Fact]
    public void Given_ABillPayAndATransfer_When_AskedWhatTheyDoToEachAccount_Then_OnlyTheirOwnChange()
    {
        // Given
        var transfer = MonthlySaving();
        var pay = transfer with { ToAccountId = null };
        var bill = pay with { EnvelopeId = Groceries };

        // When
        var changes = new[] { bill, pay, transfer }.Select(each => (each.ChangeTo(Everyday), each.ChangeTo(Savings), each.ComesIn));

        // Then
        changes.Should().Equal(
            (Dollars(-200m), Money.Zero, false),
            (Dollars(200m), Money.Zero, true),
            (Dollars(-200m), Dollars(200m), false));
    }
}
