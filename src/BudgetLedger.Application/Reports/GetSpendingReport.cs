using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

/// <summary>
/// Query: what was spent, less refunds, in a month and the five before it.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class GetSpendingReport(ILedgerStore ledgers)
{
    private const int _months = 6;

    public async Task<SpendingReport> ExecuteAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);

        var months = Enumerable.Range(0, _months)
            .Select(number => month.AddMonths(number - _months + 1))
            .Select(each => new MonthSpending(each, ledger.Envelopes.Aggregate(Money.Zero, (total, envelope) => total + ledger.Spent(envelope.Id, each))))
            .ToList();

        var envelopes = ledger.Envelopes
            .Select(envelope => new EnvelopeSpending(envelope.Id, envelope.Name, ledger.Spent(envelope.Id, month), ledger.Spent(envelope.Id, month.AddMonths(-1))))
            .Where(envelope => envelope.Spent != Money.Zero || envelope.SpentMonthBefore != Money.Zero)
            .OrderByDescending(envelope => envelope.Spent.Cents)
            .ToList();

        return new SpendingReport(months, envelopes);
    }
}
