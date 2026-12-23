namespace BudgetLedger.Application.Entries;

/// <summary>
/// Reads the list of entries, which is kept up to date as events are saved.
/// </summary>
public interface IEntryReader
{
    /// <summary>
    /// Finds the entries in a range of dates, newest first.
    /// </summary>
    /// <param name="householdId">Whose entries to find.</param>
    /// <param name="first">The first date to include.</param>
    /// <param name="last">The last date to include.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    Task<IReadOnlyList<Entry>> ListAsync(Guid householdId, DateOnly first, DateOnly last, CancellationToken cancellationToken);
}
