using BudgetLedger.Application.Entries;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

/// <summary>
/// Lists the entries that the test really recorded, newest first.
/// </summary>
/// <param name="history">What happened so far.</param>
internal sealed class RecordedEntryReader(Func<IReadOnlyList<LedgerEvent>> history) : IEntryReader
{
    public Task<IReadOnlyList<Entry>> ListAsync(Guid householdId, DateOnly first, DateOnly last, CancellationToken cancellationToken)
    {
        var undone = history().OfType<EntryUndone>().Select(entry => entry.EntryId).ToHashSet();
        var entries = history().Select(happened => Entry.From(happened, householdId)).OfType<Entry>().Where(entry => !undone.Contains(entry.Id));

        return Task.FromResult<IReadOnlyList<Entry>>([.. entries.Reverse().OrderByDescending(entry => entry.Date)]);
    }
}
