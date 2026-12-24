using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Entries;

public sealed class EntryCommands(ILedgerStore ledgers, TimeProvider clock)
{
    public Task<Guid> RecordIncomeAsync(Guid householdId, Guid accountId, Money amount, DateOnly date, string description, Guid? replaces, CancellationToken cancellationToken) =>
        RecordAsync(householdId, replaces, (ledger, id) => ledger.RecordIncome(id, accountId, amount, date, description, clock.Today()), cancellationToken);

    public Task<Guid> RecordSpendingAsync(Guid householdId, Guid accountId, Guid envelopeId, Money amount, DateOnly date, string description, Guid? replaces, CancellationToken cancellationToken) =>
        RecordAsync(householdId, replaces, (ledger, id) => ledger.RecordSpending(id, accountId, envelopeId, amount, date, description, clock.Today()), cancellationToken);

    public Task<Guid> RecordRefundAsync(Guid householdId, Guid accountId, Guid envelopeId, Money amount, DateOnly date, string description, Guid? replaces, CancellationToken cancellationToken) =>
        RecordAsync(householdId, replaces, (ledger, id) => ledger.RecordRefund(id, accountId, envelopeId, amount, date, description, clock.Today()), cancellationToken);

    public Task<Guid> RecordTransferAsync(Guid householdId, Guid fromAccountId, Guid toAccountId, Money amount, DateOnly date, string description, Guid? replaces, CancellationToken cancellationToken) =>
        RecordAsync(householdId, replaces, (ledger, id) => ledger.RecordTransfer(id, fromAccountId, toAccountId, amount, date, description, clock.Today()), cancellationToken);

    public Task UndoAsync(Guid householdId, Guid entryId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.UndoEntry(entryId), cancellationToken);

    private async Task<Guid> RecordAsync(Guid householdId, Guid? replaces, Action<Ledger, Guid> record, CancellationToken cancellationToken)
    {
        var id = clock.NewId();
        await ledgers.ChangeAsync(
            householdId,
            ledger =>
            {
                // Fixing an entry undoes it and records the right one together, so a refusal leaves the old one alone.
                if (replaces is { } mistake)
                {
                    ledger.UndoEntry(mistake);
                }

                record(ledger, id);
            },
            cancellationToken);

        return id;
    }
}
