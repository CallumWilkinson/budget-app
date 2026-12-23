using BudgetLedger.Application.Entries;

namespace BudgetLedger.Application.Tests;

internal sealed class InMemoryEntryReader(params Entry[] entries) : IEntryReader
{
    public Task<IReadOnlyList<Entry>> ListAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Entry>>(entries);
}
