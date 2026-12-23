using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

/// <summary>
/// The worked example Callum approved: $1,000 to start, $2,000 of pay each month and three envelopes.
/// </summary>
public sealed class CarryOverTests : LedgerTestBase
{
    private static readonly Guid Rent = Guid.NewGuid();

    private static readonly LedgerEvent[] TwoMonths =
    [
        Opened(Everyday, 1000m), Created(Groceries), Created(Fun), new EnvelopeCreated(Rent, "Rent"),

        Paid(2000m, new DateOnly(2026, 1, 15)),
        Assigned(Groceries, 500m, January), Assigned(Fun, 100m, January), Assigned(Rent, 1800m, January),
        Spent(Groceries, 430m, new DateOnly(2026, 1, 20)), Spent(Fun, 130m, new DateOnly(2026, 1, 31)), Spent(Rent, 1800m, new DateOnly(2026, 1, 1)),

        Paid(2000m, new DateOnly(2026, 2, 15)),
        Assigned(Groceries, 450m, February), Assigned(Fun, 100m, February), Assigned(Rent, 1800m, February),
        Spent(Groceries, 480m, new DateOnly(2026, 2, 1)), Spent(Fun, 50m, new DateOnly(2026, 2, 10)), Spent(Rent, 1800m, new DateOnly(2026, 2, 1)),
    ];

    [Fact]
    public void Given_TheWorkedExample_When_JanuaryEnds_Then_LeftoversAndShortfallsStayInTheirEnvelopes()
    {
        // Given
        var ledger = Ledger.Replay(TwoMonths);

        // When
        var left = new[] { Groceries, Fun, Rent }.Select(envelope => ledger.EnvelopeBalance(envelope, January));

        // Then
        left.Should().Equal(Dollars(70m), Dollars(-30m), Dollars(0m));
    }

    [Fact]
    public void Given_TheWorkedExample_When_FebruaryEnds_Then_ItBuiltOnWhatJanuaryLeft()
    {
        // Given
        var ledger = Ledger.Replay(TwoMonths);

        // When
        var left = new[] { Groceries, Fun, Rent }.Select(envelope => ledger.EnvelopeBalance(envelope, February));

        // Then
        left.Should().Equal(Dollars(40m), Dollars(20m), Dollars(0m));
    }

    [Fact]
    public void Given_TheWorkedExample_When_EachMonthEnds_Then_UnassignedMoneyMatches()
    {
        // Given
        var ledger = Ledger.Replay(TwoMonths);

        // When
        var unassigned = new[] { January, February }.Select(ledger.Unassigned);

        // Then
        unassigned.Should().Equal(Dollars(600m), Dollars(250m));
    }

    [Fact]
    public void Given_TheWorkedExample_When_TheAccountIsChecked_Then_ItHoldsEnvelopesPlusUnassigned()
    {
        // Given
        var ledger = Ledger.Replay(TwoMonths);

        // When
        var balance = ledger.AccountBalance(Everyday);

        // Then
        balance.Should().Be(Dollars(310m));
    }

    [Fact]
    public void Given_TheWorkedExample_When_FebruaryIsReadOnItsOwn_Then_JanuarysAmountsAreLeftOut()
    {
        // Given
        var ledger = Ledger.Replay(TwoMonths);

        // When
        var groceries = new[] { ledger.Assigned(Groceries, February), ledger.Spent(Groceries, February) };

        // Then
        groceries.Should().Equal(Dollars(450m), Dollars(480m));
    }

    [Fact]
    public void Given_AForgottenJanuaryPurchase_When_AddedInFebruary_Then_FebruaryIsCorrectedToo()
    {
        // Given
        var ledger = Ledger.Replay(TwoMonths);

        // When
        ledger.RecordSpending(Entry, Everyday, Groceries, Dollars(15m), new DateOnly(2026, 1, 30), "Forgotten", Today);

        // Then
        new[] { January, February }.Select(month => ledger.EnvelopeBalance(Groceries, month)).Should().Equal(Dollars(55m), Dollars(25m));
    }

    [Fact]
    public void Given_PastEvents_When_Replayed_Then_NoneAreSavedAgain()
    {
        // Given
        var history = TwoMonths;

        // When
        var ledger = Ledger.Replay(history);

        // Then
        ledger.NewEvents.Should().BeEmpty();
    }

    [Fact]
    public void Given_AnEventTheLedgerDoesNotKnow_When_Replayed_Then_ItFailsInsteadOfLosingMoney()
    {
        // Given
        LedgerEvent[] history = [new UnknownEvent()];

        // When
        var replay = () => Ledger.Replay(history);

        // Then
        replay.Should().Throw<NotSupportedException>().WithMessage("Unknown event UnknownEvent.");
    }

    private sealed record UnknownEvent : LedgerEvent;
}
