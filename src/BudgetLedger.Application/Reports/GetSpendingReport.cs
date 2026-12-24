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
    private const int _year = 12;

    public async Task<SpendingReport> ExecuteAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);

        var months = LastMonths(month, each => Total(ledger.Envelopes.Select(envelope => ledger.Spent(envelope.Id, each))));

        var income = await IncomeAsync(householdId, month, 1, cancellationToken);

        return new SpendingReport(income, months[^1].Total, months, LastMonths(month, ledger.InAccounts), ByEnvelope(ledger, month, 1));
    }

    /// <summary>What came in and what was spent, less refunds, in the twelve months that end with a month.</summary>
    /// <param name="householdId">Whose money it is.</param>
    /// <param name="month">The first day of the last month.</param>
    /// <param name="cancellationToken">Stops the query.</param>
    public async Task<YearReport> ForYearAsync(Guid householdId, DateOnly month, CancellationToken cancellationToken)
    {
        var envelopes = ByEnvelope(await ledgers.LoadAsync(householdId, cancellationToken), month, _year);
        var income = await IncomeAsync(householdId, month, _year, cancellationToken);

        return new YearReport(income, Total(envelopes.Select(envelope => envelope.Spent)), envelopes);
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

    private static List<EnvelopeSpending> ByEnvelope(Ledger ledger, DateOnly lastMonth, int months)
    {
        Money SpentUntil(Guid envelopeId, DateOnly last) =>
            Total(Enumerable.Range(0, months).Select(back => ledger.Spent(envelopeId, last.AddMonths(-back))));

        return ledger.Envelopes
            .Select(envelope => new EnvelopeSpending(envelope.Id, envelope.Name, SpentUntil(envelope.Id, lastMonth), SpentUntil(envelope.Id, lastMonth.AddMonths(-months))))
            .Where(envelope => envelope.Spent != Money.Zero || envelope.SpentBefore != Money.Zero)
            .OrderByDescending(envelope => envelope.Spent.Cents)
            .ToList();
    }

    private async Task<Money> IncomeAsync(Guid householdId, DateOnly lastMonth, int months, CancellationToken cancellationToken)
    {
        var found = await entries.ListAsync(householdId, lastMonth.AddMonths(1 - months), lastMonth.AddMonths(1).AddDays(-1), cancellationToken);

        return Total(found.Where(entry => entry.Kind is EntryKind.Income).Select(entry => entry.Amount));
    }

    private static Money Total(IEnumerable<Money> amounts) => amounts.Aggregate(Money.Zero, (total, amount) => total + amount);

    private static List<MonthTotal> LastMonths(DateOnly month, Func<DateOnly, Money> totalOf) =>
        Enumerable.Range(1 - _months, _months)
            .Select(offset => month.AddMonths(offset))
            .Select(each => new MonthTotal(each, totalOf(each)))
            .ToList();
}
