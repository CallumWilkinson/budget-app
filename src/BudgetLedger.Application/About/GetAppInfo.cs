using BudgetLedger.Domain;

namespace BudgetLedger.Application.About;

/// <summary>
/// Query: describes the running application. Used by the placeholder UI to prove the stack is wired end to end.
/// </summary>
public static class GetAppInfo
{
    public static AppInfo Execute() => new("budget-ledger", Money.Currency);
}
