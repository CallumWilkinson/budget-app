namespace BudgetLedger.Application.Entries;

/// <summary>
/// Reads the list of entries, which is kept up to date as events are saved.
/// </summary>
public interface IEntryReader
{
    Task<IReadOnlyList<Entry>> ListAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken);
}
