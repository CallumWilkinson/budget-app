using BudgetLedger.Application.Bills;
using BudgetLedger.Application.Entries;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

/// <summary>Today is 1 March 2026 in all of them.</summary>
public sealed class RegularPaymentTests : ApplicationTestBase
{
    [Theory]
    [InlineData("2026-02-08", "2026-02-15", "2026-02-22", BillFrequency.Weekly, "2026-03-01")]
    [InlineData("2026-01-19", "2026-02-02", "2026-02-16", BillFrequency.Fortnightly, "2026-03-02")]
    [InlineData("2025-12-31", "2026-01-31", "2026-02-28", BillFrequency.Monthly, "2026-03-31")]
    [InlineData("2025-08-20", "2025-11-20", "2026-02-20", BillFrequency.Quarterly, "2026-05-20")]
    public async Task Given_TheSamePaymentThreeTimes_When_RegularPaymentsAreFound_Then_ItSaysHowOftenAndWhenItIsNext(string first, string second, string third, BillFrequency every, string next)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var fun = await CreateEnvelopeAsync("Fun");
        var entries = new[] { first, second, third }.Select(date => Paid("Netflix", account, fun, 17m, Day(date)));

        // When
        var regular = await FindRegularPaymentsAsync([.. entries]);

        // Then
        regular.Should().Equal(new RegularPayment("Netflix", Money.FromDollars(17m), Day(next), every, account, fun));
    }

    [Theory]
    [InlineData("2025-12-23", "2026-01-20", "2026-02-20", true)]
    [InlineData("2025-12-24", "2026-01-20", "2026-02-20", false)]
    [InlineData("2025-12-17", "2026-01-20", "2026-02-17", true)]
    [InlineData("2025-12-17", "2026-01-21", "2026-02-17", false)]
    public async Task Given_PaymentsAFewDaysOff_When_RegularPaymentsAreFound_Then_ThreeDaysStillCount(string first, string second, string third, bool isRegular)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var fun = await CreateEnvelopeAsync("Fun");
        var entries = new[] { first, second, third }.Select(date => Paid("Netflix", account, fun, 17m, Day(date)));

        // When
        var regular = await FindRegularPaymentsAsync([.. entries]);

        // Then
        regular.Any().Should().Be(isRegular);
    }

    [Theory]
    [InlineData("2026-01-27", true)]
    [InlineData("2026-01-26", false)]
    public async Task Given_APaymentThatIsLate_When_RegularPaymentsAreFound_Then_ItHasStoppedAfterThreeDays(string lastPaid, bool isRegular)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var last = Day(lastPaid);

        // When
        var regular = await FindRegularPaymentsAsync(
            Received("Pay", account, 900m, last.AddDays(-62)),
            Received("Pay", account, 900m, last.AddDays(-31)),
            Received("Pay", account, 900m, last));

        // Then
        regular.Any().Should().Be(isRegular);
    }

    [Fact]
    public async Task Given_ABankThatAddsNumbers_When_RegularPaymentsAreFound_Then_TheNewestDescriptionNamesIt()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);

        // When
        var regular = await FindRegularPaymentsAsync(
            Received("PAY 0801", account, 900m, FirstOfMarch.AddDays(-21)),
            Received("Pay 0802", account, 900m, FirstOfMarch.AddDays(-14)),
            Received("Pay 0803", account, 900m, FirstOfMarch.AddDays(-7)));

        // Then
        regular.Single().Name.Should().Be("Pay 0803");
    }

    [Fact]
    public async Task Given_ADescriptionLongerThanABillsName_When_RegularPaymentsAreFound_Then_ItIsCutToFit()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);

        // When
        var regular = await FindRegularPaymentsAsync([.. Weekly(date => Received(new string('x', 101), account, 900m, date))]);

        // Then
        regular.Single().Name.Should().Be(new string('x', 100));
    }

    [Fact]
    public async Task Given_ABillThatWasStopped_When_RegularPaymentsAreFound_Then_ItIsNotOfferedAgain()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var fun = await CreateEnvelopeAsync("Fun");
        var bill = await AddBillAsync("Netflix", account, fun, 17m);
        await Bills.StopAsync(Household, bill, CancellationToken.None);

        // When
        var regular = await FindRegularPaymentsAsync([.. Weekly(date => Paid("Netflix", account, fun, 17m, date))]);

        // Then
        regular.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_APaymentThatBecameARegularTransfer_When_RegularPaymentsAreFound_Then_ItIsNotOfferedAgain()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var fun = await CreateEnvelopeAsync("Fun");
        await Bills.AddAsync(Household, "To savings", account, null, Money.FromDollars(20m), FirstOfMarch, BillFrequency.Weekly, savings, CancellationToken.None);

        // When
        var regular = await FindRegularPaymentsAsync([.. Weekly(date => Paid("To savings", account, fun, 20m, date))]);

        // Then
        regular.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_EntriesThatAreNotOnePayment_When_RegularPaymentsAreFound_Then_NoneShow()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var other = await OpenAccountAsync("Savings", 100m);
        var home = await CreateEnvelopeAsync("Home");
        DateOnly[] weeks = [FirstOfMarch.AddDays(-21), FirstOfMarch.AddDays(-14), FirstOfMarch.AddDays(-7)];
        var split = Guid.NewGuid();

        // When
        var regular = await FindRegularPaymentsAsync(
        [
            Received("Only twice", account, 1m, weeks[1]),
            Received("Only twice", account, 1m, weeks[2]),
            Received("Other amount", account, 2m, weeks[0]),
            Received("Other amount", account, 2m, weeks[1]),
            Received("Other amount", account, 3m, weeks[2]),
            Received("Other account", account, 4m, weeks[0]),
            Received("Other account", account, 4m, weeks[1]),
            Received("Other account", other, 4m, weeks[2]),
            Received("Came back", account, 5m, weeks[0]),
            Received("Came back", account, 5m, weeks[1]),
            Paid("Came back", account, home, 5m, weeks[2]),
            .. weeks.Select(week => Received("123", account, 6m, week)),
            .. weeks.Select(week => Paid("Split", account, home, 7m, week) with { SplitId = split }),
            .. weeks.Select(week => Received("Moved", account, 8m, week) with { Kind = EntryKind.Transfer }),
            .. weeks.Select(week => Received("Given back", account, 9m, week) with { Kind = EntryKind.Refund }),
            .. weeks.Select(week => Received("Corrected", account, 10m, week) with { Kind = EntryKind.Correction }),
        ]);

        // Then
        regular.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_BillsAndThingsPutAway_When_RegularPaymentsAreFound_Then_OnlyWhatCanBeAddedShowsSoonestFirst()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var closed = await OpenAccountAsync("Closed", 0m);
        var other = await OpenAccountAsync("Savings", 0m);
        var home = await CreateEnvelopeAsync("Home");
        var archived = await CreateEnvelopeAsync("Archived");
        await AddBillAsync("Already by name", account, home, 1m);
        await AddBillAsync("Its amount", account, home, 2m, BillFrequency.Weekly);
        await Bills.AddAsync(Household, "Save", account, null, Money.FromDollars(3m), FirstOfMarch, BillFrequency.Weekly, other, CancellationToken.None);
        await Accounts.CloseAsync(Household, closed, CancellationToken.None);
        await Envelopes.ArchiveAsync(Household, archived, CancellationToken.None);

        // When
        var regular = await FindRegularPaymentsAsync(
        [
            .. Weekly(date => Paid("Later", account, home, 10m, date.AddDays(1))),
            .. Weekly(date => Paid("ALREADY BY NAME", account, home, 11m, date)),
            .. Weekly(date => Paid("Already by amount", account, home, 2m, date)),
            .. Enumerable.Range(0, 3).Select(fortnights => Paid("Same amount, less often", account, home, 2m, FirstOfMarch.AddDays(-14 * fortnights))),
            .. Weekly(date => Paid("Bill of another account", other, home, 2m, date)),
            .. Weekly(date => Received("As much comes in", account, 2m, date.AddDays(-1))),
            .. Weekly(date => Paid("As much is saved", account, home, 3m, date.AddDays(-2))),
            .. Weekly(date => Received("Closed", closed, 12m, date)),
            .. Weekly(date => Paid("Archived", account, archived, 13m, date)),
        ]);

        // Then
        regular.Select(payment => payment.Name).Should().Equal("As much is saved", "As much comes in", "Bill of another account", "Later", "Same amount, less often");
    }

    private static IEnumerable<Entry> Weekly(Func<DateOnly, Entry> entry) =>
        new[] { FirstOfMarch.AddDays(-21), FirstOfMarch.AddDays(-14), FirstOfMarch.AddDays(-7) }.Select(entry);

    private static Entry Paid(string description, Guid account, Guid envelope, decimal amount, DateOnly date) =>
        new(Guid.NewGuid(), Household, EntryKind.Spending, date, Money.FromDollars(amount), description, account, EnvelopeId: envelope);

    private static Entry Received(string description, Guid account, decimal amount, DateOnly date) =>
        new(Guid.NewGuid(), Household, EntryKind.Income, date, Money.FromDollars(amount), description, account);

    private static DateOnly Day(string day) => DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture);

    private Task<Guid> AddBillAsync(string name, Guid account, Guid envelope, decimal amount, BillFrequency every = BillFrequency.Yearly) =>
        Bills.AddAsync(Household, name, account, envelope, Money.FromDollars(amount), FirstOfMarch, every, null, CancellationToken.None);
}
