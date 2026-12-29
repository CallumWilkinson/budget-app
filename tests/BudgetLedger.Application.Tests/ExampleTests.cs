using BudgetLedger.Application.Budgets;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

public sealed class ExampleTests : ApplicationTestBase
{
    [Fact]
    public async Task Given_AnEmptyBudget_When_ExamplesAreAdded_Then_ThisMonthHasMoneyInEnvelopes()
    {
        // Given
        var firstDayOfTheMonth = FirstOfMarch;

        // When
        await AddExamplesAsync();

        // Then
        (await GetMonthBudgetAsync(firstDayOfTheMonth)).Envelopes
            .Select(envelope => (envelope.Name, envelope.Assigned, envelope.Spent))
            .Should().Equal(
                ("Eating out", Money.FromDollars(180m), Money.Zero),
                ("Emergency fund", Money.FromDollars(900m), Money.Zero),
                ("Groceries", Money.FromDollars(620m), Money.Zero),
                ("Holiday", Money.FromDollars(500m), Money.Zero),
                ("Phone and internet", Money.FromDollars(95m), Money.Zero),
                ("Rent", Money.FromDollars(2100m), Money.FromDollars(2100m)),
                ("Transport", Money.FromDollars(140m), Money.Zero));
    }

    [Theory]
    [InlineData("2026-02-28")]
    [InlineData("2028-02-29")]
    [InlineData("2026-12-01")]
    [InlineData("2027-01-14")]
    [InlineData("2027-01-31")]
    public async Task Given_AnyDayOfTheMonth_When_ExamplesAreAdded_Then_NoMoreIsAssignedThanThereIs(string today)
    {
        // Given
        var day = DateOnly.Parse(today, System.Globalization.CultureInfo.InvariantCulture);

        // When
        await AddExamplesAsync(day);

        // Then
        (await GetMonthBudgetAsync(day)).CanAssign.Cents.Should().BePositive();
    }

    [Fact]
    public async Task Given_TheTwentiethOfTheMonth_When_ExamplesAreAdded_Then_OnlyEatingOutIsOverspent()
    {
        // Given
        var today = new DateOnly(2026, 12, 20);

        // When
        await AddExamplesAsync(today);

        // Then
        (await GetMonthBudgetAsync(today)).Envelopes
            .Where(envelope => envelope.Left.IsNegative)
            .Select(envelope => (envelope.Name, envelope.Left))
            .Should().Equal(("Eating out", Money.FromDollars(-2.60m)));
    }

    [Fact]
    public async Task Given_TheirOwnAccount_When_ExamplesAreAdded_Then_ItIsRefused()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);

        // When
        var add = () => AddExamplesAsync();

        // Then
        await add.Should().ThrowAsync<RefusedException>().WithMessage("Example money can only go into an empty budget.");
    }

    [Fact]
    public async Task Given_TheirOwnEnvelope_When_ExamplesAreAdded_Then_ItIsRefused()
    {
        // Given
        await CreateEnvelopeAsync("Rent");

        // When
        var add = () => AddExamplesAsync();

        // Then
        await add.Should().ThrowAsync<RefusedException>().WithMessage("Example money can only go into an empty budget.");
    }

    [Fact]
    public async Task Given_TheFifthOfAMonth_When_ExamplesAreAdded_Then_EachBillIsDueNextAfterToday()
    {
        // Given
        var today = new DateOnly(2026, 3, 5);

        // When
        await AddExamplesAsync(today);

        // Then
        (await ListBillsAsync()).Select(bill => (bill.Name, bill.Due)).Should().Equal(
            ("Phone and internet", new DateOnly(2026, 3, 8)),
            ("Pay on the 15th", new DateOnly(2026, 3, 15)),
            ("Pay on the 1st", new DateOnly(2026, 4, 1)),
            ("Rent", new DateOnly(2026, 4, 1)));
    }

    [Fact]
    public async Task Given_ExampleMoney_When_TheBudgetIsRead_Then_ItSaysThatItIsAnExample()
    {
        // Given
        var month = FirstOfMarch;

        // When
        await AddExamplesAsync();

        // Then
        (await GetMonthBudgetAsync(month)).IsExample.Should().BeTrue();
    }

    [Fact]
    public async Task Given_ExampleMoney_When_ItIsCleared_Then_TheBudgetIsLikeNew()
    {
        // Given
        await AddExamplesAsync();

        // When
        await ClearExamplesAsync();

        // Then
        (await GetMonthBudgetAsync(FirstOfMarch)).Should().BeEquivalentTo(new MonthBudget(Money.Zero, Money.Zero, Money.Zero, Money.Zero, [], IsExample: false, StartFrom: null));
    }
}
