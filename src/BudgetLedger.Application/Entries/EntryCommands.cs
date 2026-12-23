using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Entries;

public sealed class EntryCommands(ILedgerStore ledgers, TimeProvider clock)
{
    public Task<Guid> RecordIncomeAsync(Guid householdId, Guid accountId, Money amount, DateOnly date, string description, CancellationToken cancellationToken) =>
        RecordAsync(householdId, (ledger, id) => ledger.RecordIncome(id, accountId, amount, date, description, clock.Today()), cancellationToken);

    public Task<Guid> RecordSpendingAsync(Guid householdId, Guid accountId, Guid envelopeId, Money amount, DateOnly date, string description, CancellationToken cancellationToken) =>
        RecordAsync(householdId, (ledger, id) => ledger.RecordSpending(id, accountId, envelopeId, amount, date, description, clock.Today()), cancellationToken);

    public Task<Guid> RecordRefundAsync(Guid householdId, Guid accountId, Guid envelopeId, Money amount, DateOnly date, string description, CancellationToken cancellationToken) =>
        RecordAsync(householdId, (ledger, id) => ledger.RecordRefund(id, accountId, envelopeId, amount, date, description, clock.Today()), cancellationToken);

    public Task<Guid> RecordTransferAsync(Guid householdId, Guid fromAccountId, Guid toAccountId, Money amount, DateOnly date, string description, CancellationToken cancellationToken) =>
        RecordAsync(householdId, (ledger, id) => ledger.RecordTransfer(id, fromAccountId, toAccountId, amount, date, description, clock.Today()), cancellationToken);

    public Task UndoAsync(Guid householdId, Guid entryId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.UndoEntry(entryId), cancellationToken);

    private async Task<Guid> RecordAsync(Guid householdId, Action<Ledger, Guid> record, CancellationToken cancellationToken)
    {
        var id = clock.NewId();
        await ledgers.ChangeAsync(householdId, ledger => record(ledger, id), cancellationToken);

        return id;
    }
}
