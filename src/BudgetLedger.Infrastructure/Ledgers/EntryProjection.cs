using BudgetLedger.Application.Entries;
using BudgetLedger.Domain.Events;
using JasperFx.Events;
using Marten;
using Marten.Events.Projections;

namespace BudgetLedger.Infrastructure.Ledgers;

/// <summary>
/// Keeps the list of entries up to date in the same transaction that saves the events.
/// </summary>
internal sealed partial class EntryProjection : EventProjection
{
    public override ValueTask ApplyAsync(IDocumentOperations operations, IEvent e, CancellationToken cancellation)
    {
        switch (e.Data)
        {
            case IncomeRecorded income:
                operations.Store(new Entry(income.EntryId, e.StreamId, EntryKind.Income, income.Date, income.Amount, income.Description, income.AccountId));
                break;
            case SpendingRecorded spending:
                operations.Store(new Entry(spending.EntryId, e.StreamId, EntryKind.Spending, spending.Date, spending.Amount, spending.Description, spending.AccountId, EnvelopeId: spending.EnvelopeId, SplitId: spending.SplitId));
                break;
            case RefundRecorded refund:
                operations.Store(new Entry(refund.EntryId, e.StreamId, EntryKind.Refund, refund.Date, refund.Amount, refund.Description, refund.AccountId, EnvelopeId: refund.EnvelopeId));
                break;
            case TransferRecorded transfer:
                operations.Store(new Entry(transfer.EntryId, e.StreamId, EntryKind.Transfer, transfer.Date, transfer.Amount, transfer.Description, transfer.FromAccountId, ToAccountId: transfer.ToAccountId));
                break;
            case BalanceCorrected correction:
                operations.Store(new Entry(correction.EntryId, e.StreamId, EntryKind.Correction, correction.Date, correction.Change, "", correction.AccountId));
                break;
            case EntryUndone undone:
                operations.Delete<Entry>(undone.EntryId);
                break;
            case BudgetCleared:
                operations.DeleteWhere<Entry>(entry => entry.HouseholdId == e.StreamId);
                break;
        }

        return ValueTask.CompletedTask;
    }
}
