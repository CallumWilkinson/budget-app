using BudgetLedger.Domain;

namespace BudgetLedger.Application.Ledgers;

/// <summary>
/// Loads and saves each household's ledger.
/// </summary>
public interface ILedgerStore
{
    Task<Ledger> LoadAsync(Guid householdId, CancellationToken cancellationToken);

    /// <summary>
    /// Makes one change and saves it. If somebody else saved first, the change is tried again on the newer ledger,
    /// so it may run more than once and is always checked against the latest balances.
    /// </summary>
    /// <param name="householdId">Whose ledger to change.</param>
    /// <param name="change">What to do to the ledger.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    Task ChangeAsync(Guid householdId, Action<Ledger> change, CancellationToken cancellationToken);
}
