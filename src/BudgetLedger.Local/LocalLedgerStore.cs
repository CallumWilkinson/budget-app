using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Local;

/// <summary>
/// Keeps the budget's events in memory. There is only one budget, so the household's ID is never looked at.
/// </summary>
/// <param name="clock">Says when a change was made.</param>
internal sealed class LocalLedgerStore(TimeProvider clock) : ILedgerStore, IEntryReader
{
    private readonly List<SavedEvent> _history = [];

    public int Count => _history.Count;

    public IEnumerable<SavedEvent> After(int count) => _history.Skip(count);

    public void Replace(IEnumerable<SavedEvent> history)
    {
        _history.Clear();
        _history.AddRange(history);
    }

    public Task<Ledger> LoadAsync(Guid householdId, CancellationToken cancellationToken) => Task.FromResult(Replay(_history));

    public Task<Ledger> LoadAsOfAsync(Guid householdId, DateTimeOffset moment, CancellationToken cancellationToken) =>
        Task.FromResult(Replay(_history.Where(saved => saved.SavedAt < moment)));

    public Task<IReadOnlyList<SavedEvent>> HistoryAsync(Guid householdId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SavedEvent>>([.. _history]);

    public Task ChangeAsync(Guid householdId, Action<Ledger> change, CancellationToken cancellationToken)
    {
        var ledger = Replay(_history);
        change(ledger);
        var now = clock.GetUtcNow();
        _history.AddRange(ledger.NewEvents.Select(happened => new SavedEvent(now, happened, By: null)));

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Entry>> ListAsync(Guid householdId, DateOnly first, DateOnly last, CancellationToken cancellationToken)
    {
        var entries = new Dictionary<Guid, Entry>();

        foreach (var happened in _history.Select(saved => saved.Event))
        {
            switch (happened)
            {
                case EntryUndone undone:
                    entries.Remove(undone.EntryId);
                    break;
                case BudgetCleared:
                    entries.Clear();
                    break;
                case var _ when Entry.From(happened, householdId) is { } entry:
                    entries[entry.Id] = entry;
                    break;
            }
        }

        // IDs made later sort later, so entries from one day stay in the order they were added.
        return Task.FromResult<IReadOnlyList<Entry>>([.. entries.Values
            .Where(entry => entry.Date >= first && entry.Date <= last)
            .OrderByDescending(entry => entry.Date)
            .ThenByDescending(entry => entry.Id)]);
    }

    private static Ledger Replay(IEnumerable<SavedEvent> history) => Ledger.Replay(history.Select(saved => saved.Event));
}
