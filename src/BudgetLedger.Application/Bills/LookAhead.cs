using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// Query: how the next two months of regular bills and pay will change each account that has any.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Says what today is.</param>
public sealed class LookAhead(ILedgerStore ledgers, TimeProvider clock)
{
    private const int _months = 2;

    public async Task<IReadOnlyList<AccountAhead>> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        var today = clock.Today();
        var bills = ledger.Bills.Where(ledger.HasOpenAccounts).ToList();

        return ledger.Accounts
            .Where(account => !account.IsClosed)
            .Select(account => new AccountAhead(
                account.Id,
                account.Name,
                ledger.AccountBalance(account.Id),
                ComingUp(ledger.AccountBalance(account.Id), bills, account.Id, today)))
            .Where(account => account.ComingUp.Count > 0)
            .ToList();
    }

    private static List<ComingUp> ComingUp(Money balance, IEnumerable<Bill> bills, Guid accountId, DateOnly today) =>
        bills
            .Where(bill => bill.ChangeTo(accountId) != Money.Zero)
            .SelectMany(bill => bill.DatesDueBy(today.AddMonths(_months)), (bill, due) => (
                Date: due < today ? today : due,
                bill.Name,
                Change: bill.ChangeTo(accountId)))
            .OrderBy(due => due.Date)
            // On one day the bills come first, because the bank may take them before the pay arrives.
            .ThenBy(due => due.Change.Cents)
            .Select(due => new ComingUp(due.Date, due.Name, due.Change, balance += due.Change))
            .ToList();
}
