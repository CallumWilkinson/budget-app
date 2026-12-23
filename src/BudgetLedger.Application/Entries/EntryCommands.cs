using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Entries;

public sealed class EntryCommands(ILedgerStore ledgers, TimeProvider clock)
{
    private const int _mostParts = 20;

    public Task<Guid> RecordIncomeAsync(Guid householdId, Guid accountId, Money amount, DateOnly date, string description, Guid? replaces, CancellationToken cancellationToken) =>
        RecordAsync(householdId, replaces, (ledger, id) => ledger.RecordIncome(id, accountId, amount, date, description, clock.Today()), cancellationToken);

    public Task<Guid> RecordSpendingAsync(Guid householdId, Guid accountId, Guid envelopeId, Money amount, DateOnly date, string description, Guid? replaces, CancellationToken cancellationToken) =>
        RecordAsync(householdId, replaces, (ledger, id) => ledger.RecordSpending(id, accountId, envelopeId, amount, date, description, clock.Today(), replaces is { } part ? ledger.SplitOf(part) : null), cancellationToken);

    /// <summary>
    /// Records one purchase as spending from several envelopes or, if any part is refused, not at all.
    /// </summary>
    /// <param name="householdId">Whose ledger to change.</param>
    /// <param name="accountId">The account it was paid from.</param>
    /// <param name="date">When it was paid.</param>
    /// <param name="description">What the household wrote about it.</param>
    /// <param name="parts">What each envelope pays.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    /// <exception cref="RefusedException">There are too few or too many parts, or one breaks a rule.</exception>
    public Task SplitSpendingAsync(Guid householdId, Guid accountId, DateOnly date, string description, IReadOnlyList<SplitPart> parts, CancellationToken cancellationToken)
    {
        if (parts.Count is < 2 or > _mostParts)
        {
            throw new RefusedException($"Split it between 2 and {_mostParts} envelopes.");
        }

        var splitId = clock.NewId();

        return ledgers.ChangeAsync(
            householdId,
            ledger =>
            {
                foreach (var part in parts)
                {
                    ledger.RecordSpending(clock.NewId(), accountId, part.EnvelopeId, part.Amount, date, description, clock.Today(), splitId);
                }
            },
            cancellationToken);
    }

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
