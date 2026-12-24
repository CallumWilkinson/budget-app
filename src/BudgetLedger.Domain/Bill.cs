namespace BudgetLedger.Domain;

/// <summary>
/// Something the household pays regularly, such as rent, or money that regularly comes in, such as pay.
/// It only reminds: no money moves until somebody says it was paid.
/// </summary>
/// <param name="Id">Identifies the bill in events.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="AccountId">The account it is paid from or into.</param>
/// <param name="EnvelopeId">The envelope it is paid from, or null for money that comes in.</param>
/// <param name="Amount">How much it was last time, or is expected to be the first time.</param>
/// <param name="FirstDue">When it was first due.</param>
/// <param name="Every">How often it comes.</param>
/// <param name="Settled">How many times it was paid or skipped.</param>
public sealed record Bill(Guid Id, string Name, Guid AccountId, Guid? EnvelopeId, Money Amount, DateOnly FirstDue, BillFrequency Every, int Settled = 0)
{
    /// <summary>When it is due next. Counting from the first time keeps a bill for the 31st at the end of every month.</summary>
    /// <exception cref="NotSupportedException">A newer version of the app saved a frequency that this one doesn't know.</exception>
    public DateOnly Due => DueAfter(Settled);

    /// <summary>How many more times it is due, up to and including a day.</summary>
    /// <param name="last">The last day that counts.</param>
    public int TimesDueBy(DateOnly last) => Enumerable.Range(Settled, int.MaxValue - Settled).TakeWhile(times => DueAfter(times) <= last).Count();

    /// <summary>Every date it is still due, up to and including a day.</summary>
    /// <param name="last">The last day that counts.</param>
    public IEnumerable<DateOnly> DatesDueBy(DateOnly last) => Enumerable.Range(Settled, TimesDueBy(last)).Select(DueAfter);

    private DateOnly DueAfter(int times) => Every switch
    {
        BillFrequency.Weekly => FirstDue.AddDays(7 * times),
        BillFrequency.Fortnightly => FirstDue.AddDays(14 * times),
        BillFrequency.Monthly => FirstDue.AddMonths(times),
        BillFrequency.Quarterly => FirstDue.AddMonths(3 * times),
        BillFrequency.Yearly => FirstDue.AddYears(times),
        _ => throw new NotSupportedException($"Unknown frequency {Every}."),
    };
}
