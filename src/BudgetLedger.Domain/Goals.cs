using BudgetLedger.Domain.Events;
using static BudgetLedger.Domain.Rules;

namespace BudgetLedger.Domain;

/// <summary>
/// What a household wants to put in an envelope every month, or to have in it by the end of some month.
/// </summary>
internal static class Goals
{
    public static EnvelopeGoalSet Set(Envelope envelope, Money goal, DateOnly? by, DateOnly today)
    {
        RefuseWhen(goal.IsNegative, "A goal can't be less than $0.");
        RefuseWhen(goal.Cents > Ledger.LargestAmount.Cents, "That amount is too large.");

        var byMonth = by is { } day ? FirstDayOf(day) : (DateOnly?)null;
        RefuseWhen(byMonth < FirstDayOf(today), "A goal can't be for a month that has passed.");
        RefuseWhen(byMonth > today.AddYears(Ledger.LongestGoalInYears), $"A goal can be up to {Ledger.LongestGoalInYears} years ahead.");

        return new EnvelopeGoalSet(envelope.Id, goal, byMonth);
    }

    /// <summary>What an envelope still needs this month to reach its goal, which can be less than $0.</summary>
    /// <param name="envelope">An envelope with a goal.</param>
    /// <param name="month">Any day in the month.</param>
    /// <param name="postings">What it holds and got.</param>
    public static Money Needed(Envelope envelope, DateOnly month, PostingList postings)
    {
        var assigned = postings.Assigned(envelope.Id, month);

        if (envelope.GoalBy is not { } by)
        {
            return envelope.Goal - assigned;
        }

        var monthsLeft = ((by.Year - month.Year) * 12) + by.Month - month.Month + 1;
        var missing = envelope.Goal - postings.InEnvelope(envelope.Id, FirstDayOf(month).AddMonths(-1));

        // Once that month has passed, or it has enough, there is nothing to ask for.
        if (monthsLeft < 1 || missing.Cents <= assigned.Cents)
        {
            return Money.Zero;
        }

        // An equal share for every month that is left, rounded up so that the last month never needs more.
        // More than enough at the start isn't shared, because all of it makes up for money taken out this month.
        return new Money(Math.Min(missing.Cents, (missing.Cents + monthsLeft - 1) / monthsLeft)) - assigned;
    }
}
