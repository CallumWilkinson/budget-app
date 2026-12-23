using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

/// <summary>
/// Works out balances from the same events as <see cref="Ledger"/>, but separately and more simply, so that a mistake in one shows up as a difference.
/// </summary>
/// <param name="events">Everything that happened, oldest first.</param>
internal sealed class SimpleCalculator(IReadOnlyList<LedgerEvent> events)
{
    private readonly HashSet<Guid> _undone = events.OfType<EntryUndone>().Select(undone => undone.EntryId).ToHashSet();

    public long AccountCents(Guid id) => events.Sum(happened => happened switch
    {
        AccountOpened e when e.AccountId == id => e.OpeningBalance.Cents,
        IncomeRecorded e when e.AccountId == id && Counts(e.EntryId) => e.Amount.Cents,
        SpendingRecorded e when e.AccountId == id && Counts(e.EntryId) => -e.Amount.Cents,
        RefundRecorded e when e.AccountId == id && Counts(e.EntryId) => e.Amount.Cents,
        BalanceCorrected e when e.AccountId == id && Counts(e.EntryId) => e.Change.Cents,
        TransferRecorded e when e.FromAccountId == id && Counts(e.EntryId) => -e.Amount.Cents,
        TransferRecorded e when e.ToAccountId == id && Counts(e.EntryId) => e.Amount.Cents,
        _ => 0,
    });

    public long EnvelopeCents(Guid id, DateOnly monthEnd) => events.Sum(happened => happened switch
    {
        MoneyAssigned e when e.EnvelopeId == id && e.Month <= monthEnd => e.Amount.Cents,
        MoneyTakenBack e when e.EnvelopeId == id && e.Month <= monthEnd => -e.Amount.Cents,
        MoneyMoved e when e.FromEnvelopeId == id && e.Month <= monthEnd => -e.Amount.Cents,
        MoneyMoved e when e.ToEnvelopeId == id && e.Month <= monthEnd => e.Amount.Cents,
        SpendingRecorded e when e.EnvelopeId == id && e.Date <= monthEnd && Counts(e.EntryId) => -e.Amount.Cents,
        RefundRecorded e when e.EnvelopeId == id && e.Date <= monthEnd && Counts(e.EntryId) => e.Amount.Cents,
        _ => 0,
    });

    public long UnassignedCents(DateOnly monthEnd) => events.Sum(happened => happened switch
    {
        AccountOpened e when e.OpenedOn <= monthEnd => e.OpeningBalance.Cents,
        IncomeRecorded e when e.Date <= monthEnd && Counts(e.EntryId) => e.Amount.Cents,
        BalanceCorrected e when e.Date <= monthEnd && Counts(e.EntryId) => e.Change.Cents,
        MoneyAssigned e when e.Month <= monthEnd => -e.Amount.Cents,
        MoneyTakenBack e when e.Month <= monthEnd => e.Amount.Cents,
        _ => 0, // including spending, which changes accounts and envelopes alike
    });

    private bool Counts(Guid entryId) => !_undone.Contains(entryId);
}
