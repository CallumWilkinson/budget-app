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
        ledger.SetGoal(Groceries, Dollars(dollars));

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
        var set = () => ledger.SetGoal(Groceries, new Money(cents));

        // Then
        set.Should().Throw<RefusedException>().WithMessage(reason);
    }

    [Fact]
    public void Given_TheLargestAmount_When_SetAsAGoal_Then_ItIsRecorded()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        ledger.SetGoal(Groceries, Ledger.LargestAmount);

        // Then
        ledger.NewEvents.Should().Equal(new EnvelopeGoalSet(Groceries, Ledger.LargestAmount));
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_ItsGoalIsSet_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var set = () => ledger.SetGoal(Groceries, Dollars(1m));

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
        assign.Should().Throw<RefusedException>().WithMessage("Every goal is already reached.");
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

    private static EnvelopeGoalSet Goal(Guid envelopeId, decimal dollars) => new(envelopeId, Dollars(dollars));
}
