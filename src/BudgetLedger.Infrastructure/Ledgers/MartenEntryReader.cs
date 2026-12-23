using BudgetLedger.Application.Entries;
using Marten;

namespace BudgetLedger.Infrastructure.Ledgers;

internal sealed class MartenEntryReader(IDocumentStore store) : IEntryReader
{
    public async Task<IReadOnlyList<Entry>> ListAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken)
    {
        var first = new DateOnly(month.Year, month.Month, 1);
        var last = new DateOnly(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
        await using var session = store.QuerySession();

        // IDs made later sort later, so entries from one day stay in the order they were added.
        return await session.Query<Entry>()
            .Where(entry => entry.HouseholdId == householdId && entry.Date >= first && entry.Date <= last)
            .OrderByDescending(entry => entry.Date)
            .ThenByDescending(entry => entry.Id)
            .ToListAsync(cancellationToken);
    }
}
