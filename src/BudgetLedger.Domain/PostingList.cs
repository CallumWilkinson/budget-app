using static BudgetLedger.Domain.Rules;

namespace BudgetLedger.Domain;

/// <summary>
/// Every posting in a ledger, and the sums of them. All balances come from here.
/// </summary>
internal sealed class PostingList
{
    private readonly List<Posting> _postings = [];

    public void ToAccount(Guid? entryId, Guid accountId, DateOnly date, Money amount) =>
        _postings.Add(new Posting(entryId, accountId, null, date, amount));

    public void ToEnvelope(Guid? entryId, Guid envelopeId, DateOnly date, Money amount) =>
        _postings.Add(new Posting(entryId, null, envelopeId, date, amount));

    public void Remove(Guid entryId) => _postings.RemoveAll(posting => posting.EntryId == entryId);

    public void Clear() => _postings.Clear();

    public IReadOnlyList<Posting> Of(Guid entryId) => _postings.FindAll(posting => posting.EntryId == entryId);

    public IEnumerable<Posting> OfEntriesIn(Guid accountId) => _postings.Where(posting => posting.AccountId == accountId && posting.EntryId is not null);

    public Money InAccount(Guid accountId) => Total(_postings.Where(posting => posting.AccountId == accountId));

    public Money InEnvelope(Guid envelopeId, DateOnly month) =>
        Total(UpToEndOf(month).Where(posting => posting.EnvelopeId == envelopeId));

    public Money Assigned(Guid envelopeId, DateOnly month) =>
        Total(During(month).Where(posting => posting.EnvelopeId == envelopeId && posting.EntryId is null));

    /// <summary>What was assigned to an envelope in the months after one, up to and including another.</summary>
    /// <param name="envelopeId">The envelope to look at.</param>
    /// <param name="month">Any day in the month that doesn't count.</param>
    /// <param name="last">Any day in the last month that counts.</param>
    public Money AssignedAfter(Guid envelopeId, DateOnly month, DateOnly last) =>
        Total(UpToEndOf(last).Where(posting => posting.EnvelopeId == envelopeId && posting.EntryId is null && FirstDayOf(posting.Date) > FirstDayOf(month)));

    public Money Spent(Guid envelopeId, DateOnly month) =>
        Money.Zero - Total(During(month).Where(posting => posting.EnvelopeId == envelopeId && posting.EntryId is not null));

    public Money Unassigned(DateOnly month) =>
        Total(UpToEndOf(month).Where(posting => posting.AccountId is not null)) - Total(UpToEndOf(month).Where(posting => posting.EnvelopeId is not null));

    public Money LowestUnassignedFrom(DateOnly month) => LowestFrom(month, Unassigned);

    public Money LowestInEnvelopeFrom(Guid envelopeId, DateOnly month) => LowestFrom(month, later => InEnvelope(envelopeId, later));

    /// <summary>A month, and every later one in which a balance changes.</summary>
    /// <param name="month">Any day in the month.</param>
    public IEnumerable<DateOnly> MonthsFrom(DateOnly month) =>
        // Balances only change in months with postings, so the others don't need checking.
        _postings
            .Select(posting => FirstDayOf(posting.Date))
            .Append(FirstDayOf(month))
            .Where(each => each >= FirstDayOf(month))
            .Distinct();

    private IEnumerable<Posting> UpToEndOf(DateOnly month) =>
        _postings.Where(posting => FirstDayOf(posting.Date) <= FirstDayOf(month));

    private IEnumerable<Posting> During(DateOnly month) =>
        _postings.Where(posting => FirstDayOf(posting.Date) == FirstDayOf(month));

    private Money LowestFrom(DateOnly month, Func<DateOnly, Money> balanceAt) =>
        // shortcut: adds everything up again for each month, fine for one household; keep running totals if it gets slow.
        new(MonthsFrom(month).Min(each => balanceAt(each).Cents));

    private static Money Total(IEnumerable<Posting> postings) =>
        postings.Aggregate(Money.Zero, (total, posting) => total + posting.Amount);
}
