using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;
using JasperFx;
using JasperFx.Events;
using Marten;

namespace BudgetLedger.Infrastructure.Ledgers;

/// <summary>
/// Keeps each household's ledger as one Marten event stream, whose ID is the household's.
/// </summary>
/// <param name="store">The Marten document store.</param>
internal sealed class MartenLedgerStore(IDocumentStore store) : ILedgerStore
{
    private const int _attempts = 10;

    public async Task<Ledger> LoadAsync(Guid householdId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();

        return Replay(await session.Events.FetchStreamAsync(householdId, token: cancellationToken));
    }

    public async Task ChangeAsync(Guid householdId, Action<Ledger> change, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await TryChangeAsync(householdId, change, cancellationToken);
                return;
            }
            catch (Exception exception) when (attempt < _attempts && exception is ConcurrencyException or ExistingStreamIdCollisionException)
            {
                // Somebody else saved first: try again on the newer ledger.
            }
        }
    }

    private static Ledger Replay(IReadOnlyList<IEvent> history) => Ledger.Replay(history.Select(saved => (LedgerEvent)saved.Data));

    private async Task TryChangeAsync(Guid householdId, Action<Ledger> change, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        var history = await session.Events.FetchStreamAsync(householdId, token: cancellationToken);
        var ledger = Replay(history);

        change(ledger);

        if (history.Count == 0)
        {
            session.Events.StartStream(householdId, ledger.NewEvents);
        }
        else
        {
            // The version the stream must reach. If somebody else saved first, it doesn't, and saving fails.
            session.Events.Append(householdId, history.Count + ledger.NewEvents.Count, ledger.NewEvents);
        }

        await session.SaveChangesAsync(cancellationToken);
    }
}
