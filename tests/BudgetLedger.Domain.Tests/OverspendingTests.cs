using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class OverspendingTests : LedgerTestBase
{
    [Fact]
    public void Given_OneEnvelopeOverspentLastMonthAndOneThisMonth_When_Covered_Then_BothGetWhatBringsThemToZero()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m), Created(Groceries), Created(Fun), Spent(Groceries, 20m, January), Assigned(Fun, 5m, February), Spent(Fun, 7.50m, February)]);

        // When
        ledger.CoverOverspending(new DateOnly(2026, 2, 14), Today);

        // Then
        ledger.NewEvents.Should().Equal(new MoneyAssigned(Fun, February, Dollars(2.50m)), new MoneyAssigned(Groceries, February, Dollars(20m)));
    }

    [Fact]
    public void Given_EnvelopesWithMoneyOrNone_When_Covered_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m), Created(Groceries), Created(Fun), Assigned(Fun, 5m, February)]);

        // When
        var cover = () => ledger.CoverOverspending(February, Today);

        // Then
        cover.Should().Throw<RefusedException>().WithMessage("Nothing is overspent.");
    }

    [Fact]
    public void Given_LessMoneyThanWasOverspent_When_Covered_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun), Spent(Groceries, 60m, February), Assigned(Fun, 30m, February), new MoneyAssigned(Fun, February, Dollars(60m))]);

        // When
        var cover = () => ledger.CoverOverspending(February, Today);

        // Then
        cover.Should().Throw<RefusedException>().WithMessage("You don't have that much unassigned money.");
    }
}
