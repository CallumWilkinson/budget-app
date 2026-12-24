using BudgetLedger.Application.Entries;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

/// <summary>
/// Lists the entries that the test really recorded, newest first.
/// </summary>
/// <param name="history">What happened so far.</param>
/// <param name="meanwhile">What somebody else does right after the entries were read.</param>
internal sealed class RecordedEntryReader(Func<IReadOnlyList<LedgerEvent>> history, Func<Task>? meanwhile = null) : IEntryReader
{
    public async Task<IReadOnlyList<Entry>> ListAsync(Guid householdId, DateOnly first, DateOnly last, CancellationToken cancellationToken)
    {
        var undone = history().OfType<EntryUndone>().Select(entry => entry.EntryId).ToHashSet();
        var entries = history()
            .Select(happened => Entry.From(happened, householdId))
            .OfType<Entry>()
            .Where(entry => !undone.Contains(entry.Id))
            .Reverse()
            .OrderByDescending(entry => entry.Date)
            .ToList();

        await (meanwhile?.Invoke() ?? Task.CompletedTask);

        return entries;
    }
}
