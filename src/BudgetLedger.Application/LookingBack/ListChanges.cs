using BudgetLedger.Application.Ledgers;

namespace BudgetLedger.Application.LookingBack;

/// <summary>
/// Query: the latest things that were done to the budget, newest first. Nothing is ever left out or rewritten,
/// so a mistake and its undoing are both there.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class ListChanges(ILedgerStore ledgers)
{
    public const int Most = 200;

    public async Task<IReadOnlyList<Change>> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        var history = await ledgers.HistoryAsync(householdId, cancellationToken);
        var writer = new ChangeWriter();

        return history
            .Select((saved, index) => new Change(index + 1, saved.SavedAt, writer.Write(saved.Event), saved.By))
            .TakeLast(Most)
            .Reverse()
            .ToList();
    }
}
