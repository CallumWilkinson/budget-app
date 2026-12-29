using System.Globalization;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

public sealed class BillCalendarTests : ApplicationTestBase
{
    [Fact]
    public async Task Given_ABill_When_TheCalendarIsMade_Then_ItIsAnEventWithAReminderTheDayBefore()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var home = await CreateEnvelopeAsync("Home");
        var id = await Bills.AddAsync(Household, @"Rent, gas; 50\50", account, home, Money.FromDollars(1_500m), new DateOnly(2026, 3, 5), BillFrequency.Weekly, null, CancellationToken.None);

        // When
        var calendar = await GetCalendarAsync();

        // Then
        calendar.Should().Equal(
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            "PRODID:-//Budget Ledger//Bills//EN",
            "BEGIN:VEVENT",
            $"UID:{id}@budget-ledger",
            "DTSTAMP:20260228T210000Z",
            "DTSTART;VALUE=DATE:20260305",
            "RRULE:FREQ=WEEKLY",
            @"SUMMARY:Rent\, gas\; 50\\50 $1\,500.00 is due",
            "TRANSP:TRANSPARENT",
            "BEGIN:VALARM",
            "ACTION:DISPLAY",
            "TRIGGER:-PT15H",
            @"DESCRIPTION:Rent\, gas\; 50\\50 $1\,500.00 is due",
            "END:VALARM",
            "END:VEVENT",
            "END:VCALENDAR",
            "");
    }

    [Fact]
    public async Task Given_RegularPay_When_TheCalendarIsMade_Then_ItSaysThatMoneyComesIn()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        await Bills.AddAsync(Household, "Pay", account, null, Money.FromDollars(900m), FirstOfMarch, BillFrequency.Fortnightly, null, CancellationToken.None);

        // When
        var calendar = await GetCalendarAsync();

        // Then
        calendar.Should().Contain("SUMMARY:Pay $900.00 comes in");
    }

    [Fact]
    public async Task Given_ABillForThe31stThatIsNextDueInFebruary_When_TheCalendarIsMade_Then_ItStartsThenAndGoesBackToThe31st()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var january = new DateOnly(2026, 1, 31);
        var id = await Bills.AddAsync(Household, "Pay", account, null, Money.FromDollars(900m), january, BillFrequency.Monthly, null, CancellationToken.None);
        await Bills.SkipAsync(Household, id, january, CancellationToken.None);

        // When
        var calendar = await GetCalendarAsync();

        // Then
        calendar.Should().ContainInConsecutiveOrder(
            "DTSTART;VALUE=DATE:20260228",
            "RRULE:FREQ=MONTHLY;BYMONTHDAY=28,29,30,31;BYSETPOS=-1");
    }

    [Fact]
    public async Task Given_ARegularTransfer_When_TheCalendarIsMade_Then_ItIsDueLikeABill()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, Money.FromDollars(200m), FirstOfMarch, BillFrequency.Monthly, savings, CancellationToken.None);

        // When
        var calendar = await GetCalendarAsync();

        // Then
        calendar.Should().Contain("SUMMARY:Save $200.00 is due");
    }

    [Fact]
    public async Task Given_ATransferToAClosedAccount_When_TheCalendarIsMade_Then_ItIsLeftOut()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, Money.FromDollars(200m), FirstOfMarch, BillFrequency.Monthly, savings, CancellationToken.None);
        await Accounts.CloseAsync(Household, savings, CancellationToken.None);

        // When
        var calendar = await GetCalendarAsync();

        // Then
        calendar.Should().NotContain("BEGIN:VEVENT");
    }

    [Theory]
    [InlineData(BillFrequency.Fortnightly, "2026-01-31", "RRULE:FREQ=WEEKLY;INTERVAL=2")]
    [InlineData(BillFrequency.Monthly, "2026-01-28", "RRULE:FREQ=MONTHLY")]
    [InlineData(BillFrequency.Monthly, "2026-01-29", "RRULE:FREQ=MONTHLY;BYMONTHDAY=28,29;BYSETPOS=-1")]
    [InlineData(BillFrequency.Quarterly, "2026-01-31", "RRULE:FREQ=MONTHLY;INTERVAL=3;BYMONTHDAY=28,29,30,31;BYSETPOS=-1")]
    [InlineData(BillFrequency.Yearly, "2026-12-30", "RRULE:FREQ=MONTHLY;INTERVAL=12;BYMONTHDAY=28,29,30;BYSETPOS=-1")]
    public async Task Given_HowOftenABillComes_When_TheCalendarIsMade_Then_ItRepeatsOnTheDaysTheAppExpects(BillFrequency every, string firstDue, string expected)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        await Bills.AddAsync(Household, "Pay", account, null, Money.FromDollars(1m), DateOnly.Parse(firstDue, CultureInfo.InvariantCulture), every, null, CancellationToken.None);

        // When
        var calendar = await GetCalendarAsync();

        // Then
        calendar.Should().Contain(expected);
    }
}
