using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Budgets;

public sealed class BudgetCommands(ILedgerStore ledgers, TimeProvider clock)
{
    public Task AssignAsync(Guid householdId, Guid envelopeId, DateOnly month, Money amount, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.Assign(envelopeId, month, amount, clock.Today()), cancellationToken);

    public Task AssignManyAsync(Guid householdId, DateOnly month, IReadOnlyList<(Guid EnvelopeId, Money Amount)> amounts, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.AssignMany(amounts, month, clock.Today()), cancellationToken);

    public Task AssignSameAsLastMonthAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.AssignSameAsLastMonth(month, clock.Today()), cancellationToken);

    public Task AssignToGoalsAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.AssignToGoals(month, clock.Today()), cancellationToken);

    public Task CoverOverspendingAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.CoverOverspending(month, clock.Today()), cancellationToken);

    public Task TakeBackAsync(Guid householdId, Guid envelopeId, DateOnly month, Money amount, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.TakeBack(envelopeId, month, amount, clock.Today()), cancellationToken);

    public Task MoveAsync(Guid householdId, Guid fromEnvelopeId, Guid toEnvelopeId, DateOnly month, Money amount, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.Move(fromEnvelopeId, toEnvelopeId, month, amount, clock.Today()), cancellationToken);
}
