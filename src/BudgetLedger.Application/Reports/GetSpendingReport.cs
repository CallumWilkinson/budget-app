using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

/// <summary>
/// Query: what came in during a month, and what was spent, less refunds, in it and the five before it, with what was in all accounts then.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class GetSpendingReport(IEntryReader entries, ILedgerStore ledgers)
{
    private const int _months = 6;

    public async Task<SpendingReport> ExecuteAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);

        var months = LastMonths(month, each => ledger.Envelopes.Aggregate(Money.Zero, (total, envelope) => total + ledger.Spent(envelope.Id, each)));

        var envelopes = ledger.Envelopes
            .Select(envelope => new EnvelopeSpending(envelope.Id, envelope.Name, ledger.Spent(envelope.Id, month), ledger.Spent(envelope.Id, month.AddMonths(-1))))
            .Where(envelope => envelope.Spent != Money.Zero || envelope.SpentMonthBefore != Money.Zero)
            .OrderByDescending(envelope => envelope.Spent.Cents)
            .ToList();

        var inMonth = await entries.ListAsync(householdId, month, month.AddMonths(1).AddDays(-1), cancellationToken);
        var income = inMonth
            .Where(entry => entry.Kind is EntryKind.Income)
            .Aggregate(Money.Zero, (total, entry) => total + entry.Amount);

        return new SpendingReport(income, months[^1].Total, months, LastMonths(month, ledger.InAccounts), envelopes);
    }

    /// <summary>What was spent from one envelope, less refunds, in a month and the five before it.</summary>
    /// <param name="householdId">Whose envelope it is.</param>
    /// <param name="envelopeId">The envelope to look at.</param>
    /// <param name="month">The first day of the last month to show.</param>
    /// <param name="cancellationToken">Stops the query.</param>
    public async Task<IReadOnlyList<MonthTotal>> ForEnvelopeAsync(Guid householdId, Guid envelopeId, DateOnly month, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);

        return LastMonths(month, each => ledger.Spent(envelopeId, each));
    }

    private static List<MonthTotal> LastMonths(DateOnly month, Func<DateOnly, Money> totalOf) =>
        Enumerable.Range(1 - _months, _months)
            .Select(offset => month.AddMonths(offset))
            .Select(each => new MonthTotal(each, totalOf(each)))
            .ToList();
}
