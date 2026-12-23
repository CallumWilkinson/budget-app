using BudgetLedger.Domain;

namespace BudgetLedger.Application.Ledgers;

/// <summary>
/// Loads and saves each household's ledger.
/// </summary>
public interface ILedgerStore
{
    Task<Ledger> LoadAsync(Guid householdId, CancellationToken cancellationToken);

    /// <summary>
    /// Rebuilds a ledger from only the events saved before a moment, which is how it looked then.
    /// </summary>
    /// <param name="householdId">Whose ledger to rebuild.</param>
    /// <param name="moment">Events saved at or after this are ignored.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    Task<Ledger> LoadAsOfAsync(Guid householdId, DateTimeOffset moment, CancellationToken cancellationToken);

    /// <summary>
    /// Everything that ever happened to a ledger, oldest first, with when it was saved.
    /// </summary>
    /// <param name="householdId">Whose history to read.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    Task<IReadOnlyList<SavedEvent>> HistoryAsync(Guid householdId, CancellationToken cancellationToken);

    /// <summary>
    /// Makes one change and saves it. Changes to one household happen one after another, so each is checked
    /// against the latest balances. If the change is refused, nothing is saved.
    /// </summary>
    /// <param name="householdId">Whose ledger to change.</param>
    /// <param name="change">What to do to the ledger.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    Task ChangeAsync(Guid householdId, Action<Ledger> change, CancellationToken cancellationToken);
}
