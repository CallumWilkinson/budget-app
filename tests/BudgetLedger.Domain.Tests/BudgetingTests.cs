using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class BudgetingTests : LedgerTestBase
{
    private static readonly DateOnly MidFebruary = new(2026, 2, 14);

    [Fact]
    public void Given_UnassignedMoney_When_SomeIsAssigned_Then_TheEnvelopeHoldsIt()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        ledger.Assign(Groceries, February, Dollars(60m), Today);

        // Then
        ledger.EnvelopeBalance(Groceries, February).Should().Be(Dollars(60m));
    }

    [Fact]
    public void Given_UnassignedMoney_When_SomeIsAssigned_Then_LessIsUnassigned()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        ledger.Assign(Groceries, February, Dollars(60m), Today);

        // Then
        ledger.Unassigned(February).Should().Be(Dollars(40m));
    }

    [Fact]
    public void Given_100Dollars_When_ItIsSharedBetweenTwoEnvelopes_Then_EachHoldsItsPart()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun)]);

        // When
        ledger.AssignMany([(Groceries, Dollars(60m)), (Fun, Dollars(40m))], February, Today);

        // Then
        (ledger.EnvelopeBalance(Groceries, February), ledger.EnvelopeBalance(Fun, February)).Should().Be((Dollars(60m), Dollars(40m)));
    }

    [Fact]
    public void Given_100Dollars_When_MoreIsSharedOut_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun)]);

        // When
        var share = () => ledger.AssignMany([(Groceries, Dollars(60m)), (Fun, Dollars(40.01m))], February, Today);

        // Then
        share.Should().Throw<RefusedException>().WithMessage("You don't have that much unassigned money.");
    }

    [Fact]
    public void Given_100Dollars_When_OneEnvelopeIsNamedTwice_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        var share = () => ledger.AssignMany([(Groceries, Dollars(1m)), (Groceries, Dollars(1m))], February, Today);

        // Then
        share.Should().Throw<RefusedException>().WithMessage("Give each envelope one amount.");
    }

    [Fact]
    public void Given_ADayInTheMiddleOfAMonth_When_MoneyIsAssigned_Then_ItCountsFromTheFirstOfThatMonth()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        ledger.Assign(Groceries, MidFebruary, Dollars(60m), Today);

        // Then
        ledger.NewEvents.Should().Equal(new MoneyAssigned(Groceries, February, Dollars(60m)));
    }

    [Fact]
    public void Given_UnassignedMoney_When_AllOfItIsAssigned_Then_NoneIsLeft()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        ledger.Assign(Groceries, February, Dollars(100m), Today);

        // Then
        ledger.CanAssign(February).Should().Be(Money.Zero);
    }

    [Fact]
    public void Given_UnassignedMoney_When_OneCentMoreIsAssigned_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        var assign = () => ledger.Assign(Groceries, February, Dollars(100.01m), Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("You don't have that much unassigned money.");
    }

    [Fact]
    public void Given_MoneyAssignedInALaterMonth_When_TheSameMoneyIsAssignedNow_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun), Assigned(Groceries, 80m, March)]);

        // When
        var assign = () => ledger.Assign(Fun, February, Dollars(21m), Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("You don't have that much unassigned money.");
    }

    [Fact]
    public void Given_PayThatArrivedInFebruary_When_ItIsAssignedInJanuary_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 0m), Paid(100m, February), Created(Groceries)]);

        // When
        var assign = () => ledger.Assign(Groceries, January, Dollars(1m), Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("You don't have that much unassigned money.");
    }

    [Fact]
    public void Given_TooLittleUnassignedMoney_When_AssigningIsRefused_Then_NothingChanges()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        AttemptRefusedAction(() => ledger.Assign(Groceries, February, Dollars(101m), Today));

        // Then
        ledger.NewEvents.Should().BeEmpty();
    }

    [Fact]
    public void Given_NoMoneyAtAll_When_AnAmountOfZeroIsAssigned_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        var assign = () => ledger.Assign(Groceries, February, Money.Zero, Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("The amount must be more than $0.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_MoneyIsAssignedToIt_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var assign = () => ledger.Assign(Groceries, February, Dollars(1m), Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_AMonthAYearAhead_When_MoneyIsAssigned_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);
        var nextFebruary = new DateOnly(2027, 2, 28);

        // When
        ledger.Assign(Groceries, nextFebruary, Dollars(1m), Today);

        // Then
        ledger.NewEvents.Should().ContainSingle();
    }

    [Fact]
    public void Given_AMonthOverAYearAhead_When_MoneyIsAssigned_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);
        var marchNextYear = new DateOnly(2027, 3, 1);

        // When
        var assign = () => ledger.Assign(Groceries, marchNextYear, Dollars(1m), Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("You can budget up to 12 months ahead.");
    }

    [Fact]
    public void Given_AnEnvelopeWithMoney_When_SomeIsTakenBack_Then_ItIsUnassignedAgain()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, February)]);

        // When
        ledger.TakeBack(Groceries, February, Dollars(60m), Today);

        // Then
        ledger.Unassigned(February).Should().Be(Dollars(100m));
    }

    [Fact]
    public void Given_AnEnvelopeWithMoney_When_MoreIsTakenBackThanItHolds_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, February)]);

        // When
        var takeBack = () => ledger.TakeBack(Groceries, February, Dollars(60.01m), Today);

        // Then
        takeBack.Should().Throw<RefusedException>().WithMessage("Groceries doesn't hold that much.");
    }

    [Fact]
    public void Given_AnAmountOfZero_When_TakenBack_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries)]);

        // When
        var takeBack = () => ledger.TakeBack(Groceries, February, Money.Zero, Today);

        // Then
        takeBack.Should().Throw<RefusedException>().WithMessage("The amount must be more than $0.");
    }

    [Fact]
    public void Given_LeftoverMoneySpentInALaterMonth_When_ItIsTakenBackFromTheEarlierMonth_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, January), Spent(Groceries, 50m, February)]);

        // When
        var takeBack = () => ledger.TakeBack(Groceries, January, Dollars(11m), Today);

        // Then
        takeBack.Should().Throw<RefusedException>().WithMessage("Groceries doesn't hold that much.");
    }

    [Fact]
    public void Given_TwoEnvelopes_When_MoneyIsMoved_Then_ItLeavesOneAndArrivesInTheOther()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun), Assigned(Groceries, 60m, February)]);

        // When
        ledger.Move(Groceries, Fun, MidFebruary, Dollars(25m), Today);

        // Then
        new[] { ledger.Assigned(Groceries, February), ledger.Assigned(Fun, February) }.Should().Equal(Dollars(35m), Dollars(25m));
    }

    [Fact]
    public void Given_TwoEnvelopes_When_MoneyIsMoved_Then_TheEventIsReadyToSave()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun), Assigned(Groceries, 60m, February)]);

        // When
        ledger.Move(Groceries, Fun, MidFebruary, Dollars(25m), Today);

        // Then
        ledger.NewEvents.Should().Equal(new MoneyMoved(Groceries, Fun, February, Dollars(25m)));
    }

    [Fact]
    public void Given_TwoEnvelopes_When_MoreIsMovedThanOneHolds_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun), Assigned(Groceries, 60m, February)]);

        // When
        var move = () => ledger.Move(Groceries, Fun, February, Dollars(61m), Today);

        // Then
        move.Should().Throw<RefusedException>().WithMessage("Groceries doesn't hold that much.");
    }

    [Fact]
    public void Given_OneEnvelope_When_MoneyIsMovedToItself_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, February)]);

        // When
        var move = () => ledger.Move(Groceries, Groceries, February, Dollars(1m), Today);

        // Then
        move.Should().Throw<RefusedException>().WithMessage("Choose two different envelopes.");
    }

    [Fact]
    public void Given_AnUnknownEnvelope_When_MoneyIsMovedIntoIt_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, February)]);

        // When
        var move = () => ledger.Move(Groceries, Fun, February, Dollars(1m), Today);

        // Then
        move.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_AnAmountOfZero_When_Moved_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun)]);

        // When
        var move = () => ledger.Move(Groceries, Fun, February, Money.Zero, Today);

        // Then
        move.Should().Throw<RefusedException>().WithMessage("The amount must be more than $0.");
    }
}
