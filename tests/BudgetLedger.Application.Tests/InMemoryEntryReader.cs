using BudgetLedger.Application.Entries;

namespace BudgetLedger.Application.Tests;

internal sealed class InMemoryEntryReader(params Entry[] entries) : IEntryReader
{
    public Task<IReadOnlyList<Entry>> ListAsync(Guid householdId, DateOnly first, DateOnly last, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Entry>>([.. entries.Where(entry => entry.Date >= first && entry.Date <= last)]);
}
