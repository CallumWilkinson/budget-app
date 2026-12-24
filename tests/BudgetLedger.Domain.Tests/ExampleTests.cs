using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class ExampleTests : LedgerTestBase
{
    [Fact]
    public void Given_AnExample_When_ItIsCleared_Then_NothingIsLeftOfIt()
    {
        // Given
        var ledger = Ledger.Replay([new ExampleStarted(), Opened(Everyday, 500m), Created(Groceries), Bill(January, BillFrequency.Monthly), Spent(Groceries, 20m, January)]);

        // When
        ledger.ClearExample();

        // Then
        (ledger.IsExample, ledger.Accounts.Count(), ledger.Envelopes.Count(), ledger.Bills.Count(), ledger.Unassigned(January)).Should().Be((false, 0, 0, 0, Money.Zero));
    }

    [Fact]
    public void Given_TheirOwnBudget_When_ItIsCleared_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 500m)]);

        // When
        var clear = () => ledger.ClearExample();

        // Then
        clear.Should().Throw<RefusedException>().WithMessage("Only example money can be cleared.");
    }

    [Fact]
    public void Given_AnExampleThatWasClearedForTheirOwnBudget_When_ItIsClearedAgain_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([new ExampleStarted(), Opened(Everyday, 1m), new BudgetCleared(), Opened(Everyday, 500m)]);

        // When
        var clear = () => ledger.ClearExample();

        // Then
        clear.Should().Throw<RefusedException>().WithMessage("Only example money can be cleared.");
    }
}
