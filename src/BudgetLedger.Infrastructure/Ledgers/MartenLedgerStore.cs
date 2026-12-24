using System.Security.Claims;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;
using BudgetLedger.Infrastructure.Users;
using JasperFx.Events;
using Marten;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace BudgetLedger.Infrastructure.Ledgers;

/// <summary>
/// Keeps each household's ledger as one Marten event stream, whose ID is the household's.
/// </summary>
/// <param name="store">The Marten document store.</param>
/// <param name="request">Says who is making a change.</param>
internal sealed class MartenLedgerStore(IDocumentStore store, IHttpContextAccessor request) : ILedgerStore
{
    public async Task<Ledger> LoadAsync(Guid householdId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();

        return Replay(await session.Events.FetchStreamAsync(householdId, token: cancellationToken));
    }

    public async Task<Ledger> LoadAsOfAsync(Guid householdId, DateTimeOffset moment, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var history = await session.Events.FetchStreamAsync(householdId, token: cancellationToken);

        return Replay(history.Where(saved => saved.Timestamp < moment));
    }

    public async Task<IReadOnlyList<SavedEvent>> HistoryAsync(Guid householdId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var history = await session.Events.FetchStreamAsync(householdId, token: cancellationToken);

        var people = await session.Query<User>().Where(user => user.HouseholdId == householdId).ToListAsync(cancellationToken);
        var names = people.ToDictionary(user => user.Id.ToString(), user => user.UserName, StringComparer.Ordinal);

        return history.Select(saved => new SavedEvent(saved.Timestamp, (LedgerEvent)saved.Data, names.GetValueOrDefault(saved.UserName ?? ""))).ToList();
    }

    public async Task ChangeAsync(Guid householdId, Action<Ledger> change, CancellationToken cancellationToken)
    {
        // Marten checks its tables on first use, over a second connection. That has to happen before waiting for a turn:
        // if enough requests are waiting to use up every connection, the one whose turn it is could never get its second.
        await store.Storage.Database.EnsureStorageExistsAsync(typeof(IEvent), cancellationToken);
        await store.Storage.Database.EnsureStorageExistsAsync(typeof(Entry), cancellationToken);

        await using var session = store.LightweightSession();
        await session.BeginTransactionAsync(cancellationToken);
        await WaitForTurnAsync(session, householdId, cancellationToken);

        var ledger = Replay(await session.Events.FetchStreamAsync(householdId, token: cancellationToken));
        change(ledger);

        // Their ID, so that no email address stays in the history for good.
        session.LastModifiedBy = request.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        session.Events.Append(householdId, ledger.NewEvents);
        await session.SaveChangesAsync(cancellationToken);
    }

    private static async Task WaitForTurnAsync(IDocumentSession session, Guid householdId, CancellationToken cancellationToken)
    {
        // PostgreSQL lets one request per household past this line at a time, until its transaction ends.
        // It works before the household has any events, when there is no row to lock yet.
        await using var command = new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtextextended($1, 0))");
        command.Parameters.Add(new NpgsqlParameter { Value = householdId.ToString() });
        await session.ExecuteAsync(command, cancellationToken);
    }

    private static Ledger Replay(IEnumerable<IEvent> history) => Ledger.Replay(history.Select(saved => (LedgerEvent)saved.Data));
}
