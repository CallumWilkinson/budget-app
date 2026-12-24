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
            case EntryUndone undone:
                operations.Delete<Entry>(undone.EntryId);
                break;
            case BudgetCleared:
                operations.DeleteWhere<Entry>(entry => entry.HouseholdId == e.StreamId);
                break;
            case LedgerEvent happened when Entry.From(happened, e.StreamId) is { } entry:
                operations.Store(entry);
                break;
        }

        return ValueTask.CompletedTask;
    }
}
