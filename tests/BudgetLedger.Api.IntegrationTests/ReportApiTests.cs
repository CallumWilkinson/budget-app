using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class ReportApiTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    [Fact]
    public async Task Given_Spending_When_ItsMonthIsReported_Then_ItShowsByEnvelope()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await AddAsync(browser, "entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 20_00, date = "2026-01-10", description = "Shop" });

        // When
        var report = await GetAsync<SpendingReportRow>(browser, "spending/2026-02");

        // Then
        report.Envelopes.Should().Equal(new EnvelopeSpendingRow("Groceries", 0, 20_00));
    }

    [Fact]
    public async Task Given_PayAndSpending_When_ItsMonthIsReported_Then_BothTotalsShow()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 50_00, date = "2026-01-31", description = "Pay" });
        await AddAsync(browser, "entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 20_00, date = "2026-01-10", description = "Shop" });

        // When
        var report = await GetAsync<SpendingReportRow>(browser, "spending/2026-01");

        // Then
        (report.Income, report.Spent).Should().Be((50_00, 20_00));
    }

    [Fact]
    public async Task Given_PayAndSpending_When_TheYearIsReported_Then_BothTotalsShow()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await AddAsync(browser, "entries/income", new { accountId = everyday, amount = 50_00, date = "2026-01-31", description = "Pay" });
        await AddAsync(browser, "entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 20_00, date = "2026-01-10", description = "Shop" });

        // When
        var report = await GetAsync<SpendingReportRow>(browser, "years/2026-06");

        // Then
        (report.Income, report.Spent, report.Envelopes.Single()).Should().Be((50_00, 20_00, new EnvelopeSpendingRow("Groceries", 20_00, 0)));
    }

    [Fact]
    public async Task Given_AnEnvelope_When_ItsSpendingIsReported_Then_ItsLastMonthIsTheOneAskedFor()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");
        await AddAsync(browser, "entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 20_00, date = "2026-01-10", description = "Shop" });

        // When
        var months = await GetAsync<MonthTotalRow[]>(browser, $"spending/2026-01/{groceries}");

        // Then
        months[^1].Should().Be(new MonthTotalRow(OpeningDay, 20_00));
    }

    [Fact]
    public async Task Given_TwoHouseholds_When_OneListsItsChanges_Then_TheyAreItsOwnFromToday()
    {
        // Given
        using var browser = await SignUpAsync();
        using var stranger = await SignUpAsync();
        await CreateEnvelopeAsync(stranger, "Secret");
        await CreateEnvelopeAsync(browser, "Food");

        // When
        var changes = await GetAsync<ChangeRow[]>(browser, "changes");

        // Then
        changes.Select(change => (change.Number, change.Text, IsRecent: change.SavedAt > DateTimeOffset.UtcNow.AddMinutes(-5)))
            .Should().Equal((1, "Created the envelope Food", true));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 0)]
    public async Task Given_AnAccountAddedToday_When_LookingBack_Then_ItIsOnlyThereFromToday(int daysFromToday, int expectedAccounts)
    {
        // Given
        using var browser = await SignUpAsync();
        await OpenAccountAsync(browser, "Everyday", 100_00);

        // When
        var day = await GetAsync<PastDayRow>(browser, $"history/{TodayInMelbourne().AddDays(daysFromToday):yyyy-MM-dd}");

        // Then
        day.Accounts.Should().HaveCount(expectedAccounts);
    }

    [Theory]
    [InlineData("history/9999-12-31", HttpStatusCode.UnprocessableEntity)]
    [InlineData("history/0001-01-01", HttpStatusCode.OK)]
    [InlineData("history/someday", HttpStatusCode.BadRequest)]
    [InlineData("spending/0001-01", HttpStatusCode.BadRequest)]
    [InlineData("years/2000-01", HttpStatusCode.OK)]
    [InlineData("entries/9999-12", HttpStatusCode.BadRequest)]
    public async Task Given_ADateAtTheEdgeOfTheCalendar_When_AskedFor_Then_ItIsAnsweredWithoutFailing(string path, HttpStatusCode expected)
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var status = await GetStatusAsync(browser, path);

        // Then
        status.Should().Be(expected);
    }
}
