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
        var envelopes = ledger.Envelopes
            .Select(envelope => Describe(ledger, envelope, month))
            .Where(envelope => !envelope.IsArchived || HasAnyMoney(envelope))
            .ToList();

        var sameAsLastMonth = ledger.SameAsLastMonth(month).Aggregate(Money.Zero, (total, last) => total + last.Amount);

        return new MonthBudget(ledger.Unassigned(month), ledger.CanAssign(month), sameAsLastMonth, envelopes);
    }

    private static EnvelopeBudget Describe(Ledger ledger, Envelope envelope, DateOnly month)
    {
        var assigned = ledger.Assigned(envelope.Id, month);
        var spent = ledger.Spent(envelope.Id, month);
        var left = ledger.EnvelopeBalance(envelope.Id, month);

        return new EnvelopeBudget(envelope.Id, envelope.Name, left - assigned + spent, assigned, spent, left, ledger.CanTakeFrom(envelope.Id, month), envelope.IsArchived);
    }

    private static bool HasAnyMoney(EnvelopeBudget envelope) =>
        new[] { envelope.CarriedOver, envelope.Assigned, envelope.Spent, envelope.Left }.Any(amount => amount != Money.Zero);
}
