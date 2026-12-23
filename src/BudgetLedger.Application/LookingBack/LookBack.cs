using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.LookingBack;

/// <summary>
/// Query: how everything looked at the end of a day, rebuilt from only what had been saved by then.
/// Something added later, even with an earlier date, wasn't known that day, so it doesn't count.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Says what today is.</param>
public sealed class LookBack(ILedgerStore ledgers, TimeProvider clock)
{
    public async Task<PastDay> ExecuteAsync(Guid householdId, DateOnly day, CancellationToken cancellationToken)
    {
        if (day > clock.Today())
        {
            throw new RefusedException("The date can't be in the future.");
        }

        var ledger = await ledgers.LoadAsOfAsync(householdId, day.EndOfDay(), cancellationToken);

        return new PastDay(ListAccounts.From(ledger), GetMonthBudget.From(ledger, day));
    }
}
