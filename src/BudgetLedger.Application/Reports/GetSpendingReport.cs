using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

/// <summary>
/// Query: what came in during a month, and what was spent, less refunds, in it and the five before it.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class GetSpendingReport(IEntryReader entries, ILedgerStore ledgers)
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

        var inMonth = await entries.ListAsync(householdId, month, month.AddMonths(1).AddDays(-1), cancellationToken);
        var income = inMonth
            .Where(entry => entry.Kind is EntryKind.Income)
            .Aggregate(Money.Zero, (total, entry) => total + entry.Amount);

        return new SpendingReport(income, months[^1].Spent, months, envelopes);
    }
}
