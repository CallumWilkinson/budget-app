using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class SameAsLastMonthTests : LedgerTestBase
{
    private static readonly DateOnly MidFebruary = new(2026, 2, 14);

    [Fact]
    public void Given_AFilledJanuary_When_FebruaryGetsTheSame_Then_EachEnvelopeGetsItsJanuaryAmount()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m), Created(Groceries), Created(Fun), Assigned(Groceries, 60m, January), Assigned(Fun, 10m, January), Assigned(Fun, 5m, January)]);

        // When
        ledger.AssignSameAsLastMonth(MidFebruary, Today);

        // Then
        ledger.NewEvents.Should().Equal(new MoneyAssigned(Fun, February, Dollars(15m)), new MoneyAssigned(Groceries, February, Dollars(60m)));
    }

    [Fact]
    public void Given_AnEnvelopeThatAlreadyGotMoney_When_TheRestGetTheSame_Then_ItIsLeftAlone()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m), Created(Groceries), Created(Fun), Assigned(Groceries, 60m, January), Assigned(Fun, 10m, January), Assigned(Groceries, 1m, February)]);

        // When
        ledger.AssignSameAsLastMonth(February, Today);

        // Then
        ledger.NewEvents.Should().Equal(new MoneyAssigned(Fun, February, Dollars(10m)));
    }

    [Fact]
    public void Given_LessMoneyThanLastMonth_When_ItGetsTheSame_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, January)]);

        // When
        var assign = () => ledger.AssignSameAsLastMonth(February, Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("You don't have that much unassigned money.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_ThereIsNothingElse_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 60m, January), Spent(Groceries, 60m, January), new EnvelopeArchived(Groceries)]);

        // When
        var assign = () => ledger.AssignSameAsLastMonth(February, Today);

        // Then
        assign.Should().Throw<RefusedException>().WithMessage("Last month has nothing left to copy.");
    }

    [Fact]
    public void Given_AnEnvelopeThatGaveMoneyAwayLastMonth_When_Copied_Then_ItGetsNothing()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m), Created(Groceries), Created(Fun), new MoneyMoved(Groceries, Fun, January, Dollars(10m))]);

        // When
        ledger.AssignSameAsLastMonth(February, Today);

        // Then
        ledger.NewEvents.Should().Equal(new MoneyAssigned(Fun, February, Dollars(10m)));
    }
}
