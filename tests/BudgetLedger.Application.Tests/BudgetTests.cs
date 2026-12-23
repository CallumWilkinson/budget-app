using BudgetLedger.Application.Budgets;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

public sealed class BudgetTests : ApplicationTestBase
{
    private static readonly DateOnly TwelfthOfFebruary = new(2026, 2, 12);

    [Fact]
    public async Task Given_MoneyAndEnvelopes_When_Budgeted_Then_EachStepIsSaved()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        var fun = await CreateEnvelopeAsync("Fun");

        // When
        await Budgets.AssignAsync(Household, groceries, February, new Money(900), CancellationToken.None);
        await Budgets.MoveAsync(Household, groceries, fun, February, new Money(200), CancellationToken.None);
        await Budgets.TakeBackAsync(Household, groceries, February, new Money(100), CancellationToken.None);

        // Then
        SavedEvents.TakeLast(3).Should().Equal(
            new MoneyAssigned(groceries, February, new Money(900)),
            new MoneyMoved(groceries, fun, February, new Money(200)),
            new MoneyTakenBack(groceries, February, new Money(100)));
    }

    [Fact]
    public async Task Given_LeftoversFromJanuary_When_FebruaryIsRead_Then_EveryColumnAddsUp()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await Budgets.AssignAsync(Household, groceries, OpeningDay, new Money(1000), CancellationToken.None);
        await Budgets.AssignAsync(Household, groceries, February, new Money(500), CancellationToken.None);
        await Entries.RecordSpendingAsync(Household, account, groceries, new Money(300), TwelfthOfFebruary, "", CancellationToken.None);
        await Budgets.TakeBackAsync(Household, groceries, FirstOfMarch, new Money(200), CancellationToken.None);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.Should().BeEquivalentTo(new MonthBudget(
            Unassigned: new Money(8500),
            CanAssign: new Money(8500),
            [new EnvelopeBudget(groceries, "Groceries", CarriedOver: new Money(1000), Assigned: new Money(500), Spent: new Money(300), Left: new Money(1200), CanTake: new Money(1000), IsArchived: false)]));
    }

    [Fact]
    public async Task Given_AnEnvelopeArchivedInMarch_When_EachMonthIsRead_Then_ItShowsOnlyWhereItWasUsed()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await Budgets.AssignAsync(Household, groceries, February, new Money(500), CancellationToken.None);
        await Budgets.TakeBackAsync(Household, groceries, FirstOfMarch, new Money(500), CancellationToken.None);
        await Envelopes.ArchiveAsync(Household, groceries, CancellationToken.None);

        // When
        var months = await Task.WhenAll(new[] { OpeningDay, February, FirstOfMarch, FirstOfMarch.AddMonths(1) }.Select(GetMonthBudgetAsync));

        // Then
        months.Select(month => month.Envelopes.Count).Should().Equal(0, 1, 1, 0);
    }
}
