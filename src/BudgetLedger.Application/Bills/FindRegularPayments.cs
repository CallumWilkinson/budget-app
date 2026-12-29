using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// Query: what the household paid, or was paid, the same amount for three times in a row at regular times, and that
/// was never a bill.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Says what today is.</param>
public sealed class FindRegularPayments(IEntryReader entries, ILedgerStore ledgers, TimeProvider clock)
{
    private const int _times = 3;

    /// <summary>A payment can move by a weekend or a holiday.</summary>
    private const int _daysFromDue = 3;

    /// <summary>Yearly isn't here, because three of those take longer than anybody waits for this.</summary>
    private static readonly BillFrequency[] Frequencies = [BillFrequency.Weekly, BillFrequency.Fortnightly, BillFrequency.Monthly, BillFrequency.Quarterly];

    public async Task<IReadOnlyList<RegularPayment>> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        var today = clock.Today();
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        var lastYear = await entries.ListAsync(householdId, today.AddYears(-1), today, cancellationToken);

        return lastYear
            .Where(entry => entry is { Kind: EntryKind.Income or EntryKind.Spending, SplitId: null } && Letters(entry.Description).Length > 0)
            .GroupBy(entry => (entry.Kind, entry.AccountId, entry.Amount, Words: Letters(entry.Description)))
            .SelectMany(same => Regular(same.Take(_times).ToList()))
            .Where(payment => payment.Due.DayNumber >= today.DayNumber - _daysFromDue && CanBeAdded(ledger, payment))
            .OrderBy(payment => payment.Due)
            .ToList();
    }

    /// <summary>The payment these entries are, or nothing when they aren't regular.</summary>
    /// <param name="newestFirst">The last few entries for the same thing.</param>
    private static IEnumerable<RegularPayment> Regular(List<Entry> newestFirst)
    {
        var last = newestFirst[0];
        var dates = newestFirst.Select(entry => entry.Date).Reverse().ToList();

        return Frequencies
            .Select(every => new Bill(last.Id, last.Description, last.AccountId, last.EnvelopeId, last.Amount, dates[0], every))
            .Where(bill => dates.Count == _times && dates.Index().All(each => DaysApart(each.Item, (bill with { Settled = each.Index }).Due) <= _daysFromDue))
            .Select(bill => new RegularPayment(bill.Name[..Math.Min(bill.Name.Length, Ledger.LongestName)], bill.Amount, (bill with { Settled = _times }).Due, bill.Every, bill.AccountId, bill.EnvelopeId));
    }

    private static bool CanBeAdded(Ledger ledger, RegularPayment payment) =>
        ledger.Accounts.Any(account => account.Id == payment.AccountId && !account.IsClosed)
        && (payment.EnvelopeId is null || ledger.Envelopes.Any(envelope => envelope.Id == payment.EnvelopeId && !envelope.IsArchived))
        && !ledger.Bills.Concat(ledger.StoppedBills).Any(bill =>
            Math.Sign(bill.ChangeTo(payment.AccountId).Cents) == (payment.EnvelopeId is null ? 1 : -1)
            && (string.Equals(Letters(bill.Name), Letters(payment.Name), StringComparison.Ordinal)
                // Another transfer can happen to be for the same amount, so only its name says that it is this one.
                || (bill.ToAccountId is null && bill.Amount == payment.Amount && bill.Every == payment.Every)));

    private static int DaysApart(DateOnly one, DateOnly other) => Math.Abs(one.DayNumber - other.DayNumber);

    /// <summary>What a description says without its numbers, because a bank often adds a date or a receipt number.</summary>
    /// <param name="description">What the entry says.</param>
    private static string Letters(string description) => string.Concat(description.Where(char.IsLetter)).ToUpperInvariant();
}
