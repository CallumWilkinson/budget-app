using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

/// <summary>
/// Keeps events in memory, so that commands and queries can be tested without a database.
/// </summary>
internal sealed class InMemoryLedgerStore : ILedgerStore
{
    private readonly Dictionary<Guid, List<LedgerEvent>> _streams = [];

    public Task<Ledger> LoadAsync(Guid householdId, CancellationToken cancellationToken) =>
        Task.FromResult(Ledger.Replay(EventsOf(householdId)));

    public DateTimeOffset? AskedMoment { get; private set; }

    public Task<Ledger> LoadAsOfAsync(Guid householdId, DateTimeOffset moment, CancellationToken cancellationToken)
    {
        AskedMoment = moment;

        return LoadAsync(householdId, cancellationToken);
    }

    /// <summary>
    /// As if Sam saved one event every minute since 1970.
    /// </summary>
    /// <param name="householdId">Whose history to read.</param>
    /// <param name="cancellationToken">Not used, because nothing waits.</param>
    public Task<IReadOnlyList<SavedEvent>> HistoryAsync(Guid householdId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SavedEvent>>(EventsOf(householdId)
            .Select((happened, minute) => new SavedEvent(DateTimeOffset.UnixEpoch.AddTicks(minute * TimeSpan.TicksPerMinute), happened, "Sam"))
            .ToList());

    public async Task ChangeAsync(Guid householdId, Action<Ledger> change, CancellationToken cancellationToken)
    {
        var ledger = await LoadAsync(householdId, cancellationToken);
        change(ledger);
        _streams[householdId] = [.. EventsOf(householdId), .. ledger.NewEvents];
    }

    public void Add(Guid householdId, IReadOnlyList<LedgerEvent> events) => _streams[householdId] = [.. EventsOf(householdId), .. events];

    public IReadOnlyList<LedgerEvent> EventsOf(Guid householdId) => _streams.GetValueOrDefault(householdId, []);
}
