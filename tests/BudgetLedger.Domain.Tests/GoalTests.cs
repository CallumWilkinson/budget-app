using System.Globalization;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class GoalTests : LedgerTestBase
{
    [Theory]
    [InlineData(60)]
    [InlineData(0)]
    public void Given_AnEnvelopeWithAGoal_When_TheGoalIsChanged_Then_TheEnvelopeHasTheNewOne(int dollars)
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), Goal(Groceries, 40m)]);

        // When
        ledger.SetGoal(Groceries, Dollars(dollars), null, Today);

        // Then
        ledger.Envelopes.Single().Goal.Should().Be(Dollars(dollars));
    }

    [Theory]
    [InlineData(-1, "A goal can't be less than $0.")]
    [InlineData(100_000_000_001, "That amount is too large.")]
    public void Given_AnImpossibleGoal_When_Set_Then_ItIsRefused(long cents, string reason)
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        var set = () => ledger.SetGoal(Groceries, new Money(cents), null, Today);

        // Then
        set.Should().Throw<RefusedException>().WithMessage(reason);
    }

    [Fact]
    public void Given_TheLargestAmount_When_SetAsAGoal_Then_ItIsRecorded()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        ledger.SetGoal(Groceries, Ledger.LargestAmount, null, Today);

        // Then
        ledger.NewEvents.Should().Equal(new EnvelopeGoalSet(Groceries, Ledger.LargestAmount));
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_ItsGoalIsSet_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var set = () => ledger.SetGoal(Groceries, Dollars(1m), null, Today);

        // Then
        set.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_OneGoalPartlyReachedAndOneNotStarted_When_GoalsAreFilled_Then_EachGetsOnlyWhatIsMissing()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m), Created(Groceries), Created(Fun), Goal(Groceries, 60m), Goal(Fun, 10m), Assigned(Groceries, 45m, February)]);

        // When
        ledger.AssignToGoals(new DateOnly(2026, 2, 14), Today);

        // Then
        ledger.NewEvents.Should().Equal(new MoneyAssigned(Fun, February, Dollars(10m)), new MoneyAssigned(Groceries, February, Dollars(15m)));
    }

    [Fact]
    public void Given_MoneyLeftOverFromJanuary_When_FebruaryIsLookedAt_Then_TheWholeGoalIsStillNeeded()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m), Created(Groceries), Goal(Groceries, 60m), Assigned(Groceries, 60m, January)]);

        // When
        var needed = ledger.NeededForGoals(February);

        // Then
        needed.Should().Equal((Groceries, Dollars(60m)));
    }

    [Fact]
    public void Given_GoalsReachedPassedRemovedAndArchived_When_GoalsAreFilled_Then_ItIsRefused()
    {
        // Given
        var old = Guid.NewGuid();
        var none = Guid.NewGuid();
        var ledger = Ledger.Replay([
            Opened(Everyday, 500m),
            Created(Groceries), Goal(Groceries, 60m), Assigned(Groceries, 60m, February),
            Created(Fun), Goal(Fun, 10m), Assigned(Fun, 11m, February),
            new EnvelopeCreated(none, "None"), Goal(none, 5m), Goal(none, 0m),
            new EnvelopeCreated(old, "Old"), Goal(old, 5m), new EnvelopeArchived(old)]);

        // When
        var assign = () => ledger.AssignToGoals(February, Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("No goal needs more money this month.");
    }

    [Fact]
    public void Given_NoGoalAndMoneyMovedOut_When_GoalsAreAdded_Then_ItNeedsNothing()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m), Created(Groceries), Created(Fun), Assigned(Groceries, 60m, January), new MoneyMoved(Groceries, Fun, February, Dollars(10m))]);

        // When
        var needed = ledger.NeededForGoals(February);

        // Then
        needed.Should().BeEmpty();
    }

    [Fact]
    public void Given_LessMoneyThanTheGoalsNeed_When_GoalsAreFilled_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 50m), Created(Groceries), Goal(Groceries, 60m)]);

        // When
        var assign = () => ledger.AssignToGoals(February, Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("You don't have that much unassigned money.");
    }

    [Theory]
    [InlineData("2026-01-31", "A goal can't be for a month that has passed.")]
    [InlineData("2056-03-01", "A goal can be up to 30 years ahead.")]
    public void Given_AMonthOutOfReach_When_AGoalIsSetForIt_Then_ItIsRefused(string by, string reason)
    {
        // Given
        var ledger = Ledger.Replay([Created(Fun)]);

        // When
        var set = () => ledger.SetGoal(Fun, Dollars(1m), DateOnly.Parse(by, CultureInfo.InvariantCulture), Today);

        // Then
        set.Should().Throw<RefusedException>().WithMessage(reason);
    }

    [Theory]
    [InlineData("2026-02-01", "2026-02-01")]
    [InlineData("2026-07-31", "2026-07-01")]
    [InlineData("2056-02-28", "2056-02-01")]
    public void Given_ADayInAMonthWithinReach_When_AGoalIsSetForIt_Then_TheMonthIsRecorded(string by, string expected)
    {
        // Given
        var ledger = Ledger.Replay([Created(Fun)]);

        // When
        ledger.SetGoal(Fun, Dollars(300m), DateOnly.Parse(by, CultureInfo.InvariantCulture), Today);

        // Then
        ledger.NewEvents.Should().Equal(new EnvelopeGoalSet(Fun, Dollars(300m), DateOnly.Parse(expected, CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("2026-01-01", 0, 0)]
    [InlineData("2026-02-01", 0, 100_00)]
    [InlineData("2026-03-01", 0, 50_00)]
    [InlineData("2026-04-01", 0, 33_34)]
    [InlineData("2026-04-01", 10, 23_34)]
    [InlineData("2027-02-01", 0, 7_70)]
    [InlineData("2026-04-01", 40, 0)]
    public void Given_AHundredDollarsMissing_When_AskedHowMuchIsNeeded_Then_ItIsAnEqualShareOfTheMonthsLeft(string by, int alreadyAssigned, int expectedCents)
    {
        // Given
        var ledger = Ledger.Replay([
            Opened(Everyday, 500m), Created(Fun), Assigned(Fun, 50m, January), GoalBy(150m, by), Assigned(Fun, alreadyAssigned, February)]);

        // When
        var needed = ledger.NeededForGoals(February);

        // Then
        needed.Sum(each => each.Amount.Cents).Should().Be(expectedCents);
    }

    [Fact]
    public void Given_MoneySpentThisMonth_When_AskedHowMuchIsNeeded_Then_OnlyLaterMonthsMakeUpForIt()
    {
        // Given
        var ledger = Ledger.Replay([
            Opened(Everyday, 500m), Created(Fun), GoalBy(100m, "2026-03-01"), Assigned(Fun, 50m, February),
            Spent(Fun, 20m, February)]);

        // When
        var needed = (InFebruary: ledger.NeededForGoals(February).Count, InMarch: ledger.NeededForGoals(March).Single().Amount);

        // Then
        needed.Should().Be((0, Dollars(70m)));
    }

    [Theory]
    [InlineData(100, 30_00)]
    [InlineData(110, 20_00)]
    [InlineData(130, 0)]
    public void Given_AReachedGoalAndThirtyDollarsMovedOut_When_AskedHowMuchIsNeeded_Then_ItIsWhatIsMissing(int saved, int expectedCents)
    {
        // Given
        var ledger = Ledger.Replay([
            Opened(Everyday, 500m), Created(Fun), Created(Groceries), GoalBy(100m, "2026-07-01"), Assigned(Fun, saved, January),
            new MoneyMoved(Fun, Groceries, February, Dollars(30m))]);

        // When
        var needed = ledger.NeededForGoals(February);

        // Then
        needed.Sum(each => each.Amount.Cents).Should().Be(expectedCents);
    }

    private static EnvelopeGoalSet GoalBy(decimal dollars, string by) => new(Fun, Dollars(dollars), DateOnly.Parse(by, CultureInfo.InvariantCulture));

    private static EnvelopeGoalSet Goal(Guid envelopeId, decimal dollars) => new(envelopeId, Dollars(dollars));
}
