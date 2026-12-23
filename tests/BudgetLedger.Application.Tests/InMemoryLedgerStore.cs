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

    public async Task ChangeAsync(Guid householdId, Action<Ledger> change, CancellationToken cancellationToken)
    {
        var ledger = await LoadAsync(householdId, cancellationToken);
        change(ledger);
        _streams[householdId] = [.. EventsOf(householdId), .. ledger.NewEvents];
    }

    public IReadOnlyList<LedgerEvent> EventsOf(Guid householdId) => _streams.GetValueOrDefault(householdId, []);
}
