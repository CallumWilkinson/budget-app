using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Reports;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

public sealed class ReportTests : ApplicationTestBase
{
    [Fact]
    public async Task Given_SpendingAcrossMonths_When_Reported_Then_SixMonthsAreTotalledLessRefunds()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var food = await CreateEnvelopeAsync("Food");
        var fun = await CreateEnvelopeAsync("Fun");
        await SpendAsync(account, food, 30m, OpeningDay);
        await SpendAsync(account, food, 20m, February);
        await SpendAsync(account, fun, 5m, February);
        await Entries.RecordRefundAsync(Household, account, food, Money.FromDollars(4m), February, "Milk", null, CancellationToken.None);
        await SpendAsync(account, fun, 99m, FirstOfMarch);

        // When
        var report = await GetSpendingReportAsync(February);

        // Then
        report.Months.Should().Equal(
            new MonthTotal(new DateOnly(2025, 9, 1), Money.Zero),
            new MonthTotal(new DateOnly(2025, 10, 1), Money.Zero),
            new MonthTotal(new DateOnly(2025, 11, 1), Money.Zero),
            new MonthTotal(new DateOnly(2025, 12, 1), Money.Zero),
            new MonthTotal(OpeningDay, Money.FromDollars(30m)),
            new MonthTotal(February, Money.FromDollars(21m)));
    }

    [Fact]
    public async Task Given_ASavingsAccountAndACreditCard_When_Reported_Then_EachMonthEndsWithTheirTotal()
    {
        // Given
        var savings = await OpenAccountAsync("Savings", 100m);
        await OpenAccountAsync("Card", -30m);
        var food = await CreateEnvelopeAsync("Food");
        await SpendAsync(savings, food, 20m, February);
        await SpendAsync(savings, food, 5m, FirstOfMarch);

        // When
        var report = await GetSpendingReportAsync(FirstOfMarch);

        // Then
        report.Balances.Should().Equal(
            new MonthTotal(new DateOnly(2025, 10, 1), Money.Zero),
            new MonthTotal(new DateOnly(2025, 11, 1), Money.Zero),
            new MonthTotal(new DateOnly(2025, 12, 1), Money.Zero),
            new MonthTotal(OpeningDay, Money.FromDollars(70m)),
            new MonthTotal(February, Money.FromDollars(50m)),
            new MonthTotal(FirstOfMarch, Money.FromDollars(45m)));
    }

    [Fact]
    public async Task Given_SeveralEnvelopes_When_Reported_Then_TheMostSpentIsFirstAndUnusedOnesAreLeftOut()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var food = await CreateEnvelopeAsync("Food");
        var fun = await CreateEnvelopeAsync("Fun");
        var gym = await CreateEnvelopeAsync("Gym");
        await CreateEnvelopeAsync("Holiday");
        await SpendAsync(account, gym, 15m, OpeningDay);
        await SpendAsync(account, food, 10m, February);
        await SpendAsync(account, fun, 40m, February);

        // When
        var report = await GetSpendingReportAsync(February);

        // Then
        report.Envelopes.Should().Equal(
            new EnvelopeSpending(fun, "Fun", Money.FromDollars(40m), Money.Zero),
            new EnvelopeSpending(food, "Food", Money.FromDollars(10m), Money.Zero),
            new EnvelopeSpending(gym, "Gym", Money.Zero, Money.FromDollars(15m)));
    }

    [Fact]
    public async Task Given_TwoEnvelopes_When_OneIsReported_Then_OnlyItsSixMonthsShow()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var food = await CreateEnvelopeAsync("Food");
        var fun = await CreateEnvelopeAsync("Fun");
        await SpendAsync(account, food, 30m, OpeningDay);
        await SpendAsync(account, food, 20m, February);
        await SpendAsync(account, fun, 5m, February);

        // When
        var months = await GetEnvelopeSpendingAsync(food, February);

        // Then
        months.Should().Equal(
            new MonthTotal(new DateOnly(2025, 9, 1), Money.Zero),
            new MonthTotal(new DateOnly(2025, 10, 1), Money.Zero),
            new MonthTotal(new DateOnly(2025, 11, 1), Money.Zero),
            new MonthTotal(new DateOnly(2025, 12, 1), Money.Zero),
            new MonthTotal(OpeningDay, Money.FromDollars(30m)),
            new MonthTotal(February, Money.FromDollars(20m)));
    }

    [Fact]
    public async Task Given_PayAndSpending_When_Reported_Then_OnlyThatMonthsPayCountsAsIncome()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 500m);
        var food = await CreateEnvelopeAsync("Food");
        await SpendAsync(account, food, 10m, February);
        var pay = NewEntry(account, EntryKind.Income, 100_00, February);
        var bonus = NewEntry(account, EntryKind.Income, 5_00, new DateOnly(2026, 2, 28));
        var lastPay = NewEntry(account, EntryKind.Income, 90_00, new DateOnly(2026, 1, 31));
        var nextPay = NewEntry(account, EntryKind.Income, 90_00, FirstOfMarch);
        var refund = NewEntry(account, EntryKind.Refund, 1_00, February);
        var correction = NewEntry(account, EntryKind.Correction, 2_00, February);

        // When
        var report = await GetSpendingReportAsync(February, pay, bonus, lastPay, nextPay, refund, correction);

        // Then
        (report.Income, report.Spent).Should().Be((Money.FromDollars(105m), Money.FromDollars(10m)));
    }

    [Fact]
    public async Task Given_TwoYearsOfSpending_When_AYearIsReported_Then_EachEnvelopeComparesItWithTheYearBefore()
    {
        // Given
        var account = await Accounts.OpenAsync(Household, "Everyday", Money.FromDollars(500m), new DateOnly(2024, 1, 1), CancellationToken.None);
        var food = await CreateEnvelopeAsync("Food");
        var fun = await CreateEnvelopeAsync("Fun");
        await SpendAsync(account, food, 1m, new DateOnly(2024, 2, 29));
        await SpendAsync(account, food, 2m, new DateOnly(2024, 3, 1));
        await SpendAsync(account, food, 4m, new DateOnly(2025, 2, 28));
        await SpendAsync(account, food, 8m, new DateOnly(2025, 3, 1));
        await SpendAsync(account, fun, 16m, new DateOnly(2026, 2, 28));
        await SpendAsync(account, food, 32m, FirstOfMarch);

        // When
        var report = await GetYearReportAsync(February);

        // Then
        report.Envelopes.Should().Equal(
            new EnvelopeSpending(fun, "Fun", Money.FromDollars(16m), Money.Zero),
            new EnvelopeSpending(food, "Food", Money.FromDollars(8m), Money.FromDollars(6m)));
    }

    [Fact]
    public async Task Given_PayInAndAroundAYear_When_ItIsReported_Then_OnlyThatYearsPayAndSpendingCount()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 500m);
        var food = await CreateEnvelopeAsync("Food");
        await SpendAsync(account, food, 10m, OpeningDay);
        await SpendAsync(account, food, 5m, February);
        var first = NewEntry(account, EntryKind.Income, 1_00, new DateOnly(2025, 3, 1));
        var last = NewEntry(account, EntryKind.Income, 2_00, new DateOnly(2026, 2, 28));
        var tooEarly = NewEntry(account, EntryKind.Income, 4_00, new DateOnly(2025, 2, 28));
        var tooLate = NewEntry(account, EntryKind.Income, 8_00, FirstOfMarch);

        // When
        var report = await GetYearReportAsync(February, first, last, tooEarly, tooLate);

        // Then
        (report.Income, report.Spent).Should().Be((Money.FromDollars(3m), Money.FromDollars(15m)));
    }

    [Theory]
    [InlineData("2026-01-15", "2026-01-15T13:00:00Z")]
    [InlineData("2025-07-15", "2025-07-15T14:00:00Z")]
    public async Task Given_ADayInMelbourne_When_LookingBack_Then_EverythingSavedUntilItsMidnightCounts(string day, string midnight)
    {
        // Given
        var lastDay = DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture);

        // When
        await LookBackAsync(lastDay);

        // Then
        AskedMoment.Should().Be(DateTimeOffset.Parse(midnight, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Given_ALedger_When_LookingBackToToday_Then_TheAccountsAndTheMonthsBudgetShow()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var food = await CreateEnvelopeAsync("Food");
        await SpendAsync(account, food, 30m, FirstOfMarch);

        // When
        var today = await LookBackAsync(FirstOfMarch);

        // Then
        (today.Accounts.Single().Balance, today.Budget.Envelopes.Single().Spent).Should().Be((Money.FromDollars(70m), Money.FromDollars(30m)));
    }

    [Fact]
    public async Task Given_Tomorrow_When_LookingBack_Then_ItIsRefused()
    {
        // Given
        var tomorrow = FirstOfMarch.AddDays(1);

        // When
        var look = () => LookBackAsync(tomorrow);

        // Then
        await look.Should().ThrowAsync<RefusedException>().WithMessage("The date can't be in the future.");
    }

    private static Entry NewEntry(Guid account, EntryKind kind, long cents, DateOnly date) =>
        new(Guid.NewGuid(), Household, kind, date, new Money(cents), "", account);

    private Task<Guid> SpendAsync(Guid account, Guid envelope, decimal amount, DateOnly date) =>
        Entries.RecordSpendingAsync(Household, account, envelope, Money.FromDollars(amount), date, "Shop", null, CancellationToken.None);
}
