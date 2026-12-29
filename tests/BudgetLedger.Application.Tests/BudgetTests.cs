using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Envelopes;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

public sealed class BudgetTests : ApplicationTestBase
{
    private static readonly DateOnly TwelfthOfFebruary = new(2026, 2, 12);

    [Fact]
    public async Task Given_NoEnvelopes_When_SeveralAreCreated_Then_EachIsInItsGroup()
    {
        // Given
        NewEnvelope[] usual = [new("Rent", "Home"), new("Groceries", "Day to day")];

        // When
        await Envelopes.CreateManyAsync(Household, usual, CancellationToken.None);

        // Then
        (await GetMonthBudgetAsync(February)).Envelopes.Select(envelope => new NewEnvelope(envelope.Name, envelope.Group))
            .Should().BeEquivalentTo(usual);
    }

    [Fact]
    public async Task Given_AnEnvelope_When_SeveralAreCreatedWithItsNameAmongThem_Then_NoneIs()
    {
        // Given
        await CreateEnvelopeAsync("Groceries");

        // When
        await AttemptAsync(() => Envelopes.CreateManyAsync(Household, [new("Rent", "Home"), new("groceries", "Home")], CancellationToken.None));

        // Then
        (await GetMonthBudgetAsync(February)).Envelopes.Should().ContainSingle();
    }

    [Theory]
    [InlineData(50, false)]
    [InlineData(51, true)]
    public async Task Given_ManyEnvelopes_When_CreatedAtOnce_Then_OnlyFiftyAreAllowed(int count, bool isRefused)
    {
        // Given
        var many = Enumerable.Range(1, count).Select(number => new NewEnvelope($"Number {number}", "")).ToList();

        // When
        var refusal = await AttemptAsync(() => Envelopes.CreateManyAsync(Household, many, CancellationToken.None));

        // Then
        refusal.Should().Be(isRefused ? "You can create up to 50 envelopes at a time." : null);
    }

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
    public async Task Given_TwoEnvelopesFilledInJanuary_When_FebruaryIsRead_Then_ItSaysWhatTheSameAgainTakes()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        await Budgets.AssignAsync(Household, await CreateEnvelopeAsync("Groceries"), OpeningDay, new Money(900), CancellationToken.None);
        await Budgets.AssignAsync(Household, await CreateEnvelopeAsync("Fun"), OpeningDay, new Money(200), CancellationToken.None);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.SameAsLastMonth.Should().Be(new Money(1100));
    }

    [Fact]
    public async Task Given_AnEnvelopeFilledInJanuary_When_FebruaryGetsTheSame_Then_ThatIsSaved()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await Budgets.AssignAsync(Household, groceries, OpeningDay, new Money(900), CancellationToken.None);

        // When
        await Budgets.AssignSameAsLastMonthAsync(Household, February, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(new MoneyAssigned(groceries, February, new Money(900)));
    }

    [Fact]
    public async Task Given_AGoalPartlyReached_When_TheMonthIsRead_Then_ItSaysWhatIsMissing()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await CreateEnvelopeAsync("Fun");
        await Envelopes.SetGoalAsync(Household, groceries, new Money(900), null, CancellationToken.None);
        await Budgets.AssignAsync(Household, groceries, February, new Money(200), CancellationToken.None);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.Envelopes.Select(envelope => (envelope.Name, envelope.Goal, envelope.Needs)).Append(("Total", Money.Zero, budget.NeededForGoals)).Should().Equal(
            ("Fun", Money.Zero, Money.Zero),
            ("Groceries", new Money(900), new Money(700)),
            ("Total", Money.Zero, new Money(700)));
    }

    [Fact]
    public async Task Given_AGoalForAMonth_When_TheBudgetIsRead_Then_ItSaysWhichMonth()
    {
        // Given
        var holiday = await CreateEnvelopeAsync("Holiday");
        await Envelopes.SetGoalAsync(Household, holiday, new Money(900), new DateOnly(2026, 5, 31), CancellationToken.None);

        // When
        var budget = await GetMonthBudgetAsync(FirstOfMarch);

        // Then
        budget.Envelopes.Select(envelope => (envelope.GoalBy, envelope.Needs)).Should().Equal((new DateOnly(2026, 5, 1), new Money(300)));
    }

    [Fact]
    public async Task Given_AGoal_When_GoalsAreFilled_Then_WhatWasMissingIsSaved()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await Envelopes.SetGoalAsync(Household, groceries, new Money(900), null, CancellationToken.None);

        // When
        await Budgets.AssignToGoalsAsync(Household, February, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(new MoneyAssigned(groceries, February, new Money(900)));
    }

    [Fact]
    public async Task Given_AnOverspentEnvelope_When_ItIsCovered_Then_WhatWasMissingIsSaved()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await Entries.RecordSpendingAsync(Household, account, groceries, new Money(900), February, "Shop", null, CancellationToken.None);

        // When
        await Budgets.CoverOverspendingAsync(Household, February, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(new MoneyAssigned(groceries, February, new Money(900)));
    }

    [Fact]
    public async Task Given_LeftoversFromJanuary_When_FebruaryIsRead_Then_EveryColumnAddsUp()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await Budgets.AssignAsync(Household, groceries, OpeningDay, new Money(1000), CancellationToken.None);
        await Budgets.AssignAsync(Household, groceries, February, new Money(500), CancellationToken.None);
        await Entries.RecordSpendingAsync(Household, account, groceries, new Money(300), TwelfthOfFebruary, "", null, CancellationToken.None);
        await Budgets.TakeBackAsync(Household, groceries, FirstOfMarch, new Money(200), CancellationToken.None);

        // When
        var budget = await GetMonthBudgetAsync(February);

        // Then
        budget.Should().BeEquivalentTo(new MonthBudget(
            Unassigned: new Money(8500),
            CanAssign: new Money(8500),
            SameAsLastMonth: Money.Zero,
            NeededForGoals: Money.Zero,
            [new EnvelopeBudget(groceries, "Groceries", CarriedOver: new Money(1000), Assigned: new Money(500), Spent: new Money(300), Left: new Money(1200), CanTake: new Money(1000), IsArchived: false, Goal: Money.Zero, GoalBy: null, Needs: Money.Zero, Group: "", Note: "", IsPinned: false)],
            IsExample: false, StartFrom: null));
    }

    [Fact]
    public async Task Given_AnEnvelope_When_ANoteIsWritten_Then_TheBudgetShowsIt()
    {
        // Given
        var car = await CreateEnvelopeAsync("Car");

        // When
        await Envelopes.NoteAsync(Household, car, "Service due in May", CancellationToken.None);

        // Then
        (await GetMonthBudgetAsync(February)).Envelopes.Single().Note.Should().Be("Service due in May");
    }

    [Fact]
    public async Task Given_AnEnvelope_When_ItIsPinned_Then_TheBudgetShowsThatItIs()
    {
        // Given
        var car = await CreateEnvelopeAsync("Car");

        // When
        await Envelopes.PinAsync(Household, car, isPinned: true, CancellationToken.None);

        // Then
        (await GetMonthBudgetAsync(February)).Envelopes.Single().IsPinned.Should().BeTrue();
    }

    [Fact]
    public async Task Given_AnEnvelope_When_ItIsGrouped_Then_TheBudgetShowsItsGroup()
    {
        // Given
        var groceries = await CreateEnvelopeAsync("Groceries");

        // When
        await Envelopes.GroupAsync(Household, groceries, "Food", CancellationToken.None);

        // Then
        (await GetMonthBudgetAsync(February)).Envelopes.Single().Group.Should().Be("Food");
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
