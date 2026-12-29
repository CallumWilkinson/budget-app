using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Budgets;

/// <summary>
/// Query: what is in each envelope in a month, and what is left to assign.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class GetMonthBudget(ILedgerStore ledgers)
{
    public async Task<MonthBudget> ExecuteAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken) =>
        From(await ledgers.LoadAsync(householdId, cancellationToken), month);

    internal static MonthBudget From(Ledger ledger, DateOnly month)
    {
        var needed = ledger.NeededForGoals(month).ToDictionary(each => each.EnvelopeId, each => each.Amount);
        var envelopes = ledger.Envelopes
            .Select(envelope => Describe(ledger, envelope, month, needed.GetValueOrDefault(envelope.Id)))
            .Where(envelope => !envelope.IsArchived || HasAnyMoney(envelope))
            .ToList();

        var sameAsLastMonth = Total(ledger.SameAsLastMonth(month).Select(last => last.Amount));

        return new MonthBudget(ledger.Unassigned(month), ledger.CanAssign(month), sameAsLastMonth, Total(needed.Values), envelopes, ledger.IsExample, StartFrom(ledger));
    }

    private static UnmatchedAccount? StartFrom(Ledger ledger) =>
        ledger.Accounts
            .Where(account => !account.IsClosed && SortBankFile.Made(account) && !ledger.IsStarted(account.Id) && ledger.EntryDays(account.Id).Any())
            .Select(account => new UnmatchedAccount(account.Id, account.Name, ledger.EntryDays(account.Id).Max()))
            .FirstOrDefault();

    private static Money Total(IEnumerable<Money> amounts) => amounts.Aggregate(Money.Zero, (total, amount) => total + amount);

    private static EnvelopeBudget Describe(Ledger ledger, Envelope envelope, DateOnly month, Money needs)
    {
        var assigned = ledger.Assigned(envelope.Id, month);
        var spent = ledger.Spent(envelope.Id, month);
        var left = ledger.EnvelopeBalance(envelope.Id, month);

        return new EnvelopeBudget(envelope.Id, envelope.Name, left - assigned + spent, assigned, spent, left, ledger.CanTakeFrom(envelope.Id, month), envelope.IsArchived, envelope.Goal, envelope.GoalBy, needs, envelope.Group, envelope.Note, envelope.IsPinned);
    }

    private static bool HasAnyMoney(EnvelopeBudget envelope) =>
        new[] { envelope.CarriedOver, envelope.Assigned, envelope.Spent, envelope.Left }.Any(amount => amount != Money.Zero);
}
