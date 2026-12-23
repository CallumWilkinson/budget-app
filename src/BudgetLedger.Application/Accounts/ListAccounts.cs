using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Accounts;

/// <summary>
/// Query: the household's open accounts and what each one holds.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class ListAccounts(ILedgerStore ledgers)
{
    public async Task<IReadOnlyList<AccountSummary>> ExecuteAsync(Guid householdId, CancellationToken cancellationToken) =>
        From(await ledgers.LoadAsync(householdId, cancellationToken));

    internal static IReadOnlyList<AccountSummary> From(Ledger ledger) =>
        ledger.Accounts
            .Where(account => !account.IsClosed)
            .Select(account => new AccountSummary(account.Id, account.Name, account.OpenedOn, ledger.AccountBalance(account.Id)))
            .ToList();
}
