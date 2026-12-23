using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class BillTests : LedgerTestBase
{
    private const string _outsideAYear = "The date must be within a year from today.";
    private const string _alreadyStopped = "That bill was already stopped.";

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
        ledger.AddBill(RentBill, " Rent ", Everyday, Groceries, Dollars(500m), firstDue, BillFrequency.Monthly, Today);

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
        var add = () => ledger.AddBill(Guid.NewGuid(), name, Everyday, Groceries, new Money(cents), DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture), BillFrequency.Monthly, Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage(reason);
    }

    [Fact]
    public void Given_AFrequencyThatDoesNotExist_When_ABillIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries)]);

        // When
        var add = () => ledger.AddBill(RentBill, "Rent", Everyday, Groceries, Dollars(1m), March, (BillFrequency)5, Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("Choose how often the bill comes.");
    }

    [Fact]
    public void Given_AClosedAccount_When_ABillIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), new AccountClosed(Everyday), Created(Groceries)]);

        // When
        var add = () => ledger.AddBill(RentBill, "Rent", Everyday, Groceries, Dollars(1m), March, BillFrequency.Monthly, Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_ABillIsAdded_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var add = () => ledger.AddBill(RentBill, "Rent", Everyday, Groceries, Dollars(1m), March, BillFrequency.Monthly, Today);

        // Then
        add.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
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
        pay.Should().Throw<RefusedException>().WithMessage("That bill was already paid or skipped.");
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
        skip.Should().Throw<RefusedException>().WithMessage("That bill isn't due for more than a year.");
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
}
