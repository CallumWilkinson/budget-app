namespace BudgetLedger.Domain;

/// <summary>
/// Something the household pays regularly, such as rent. It only reminds: no money moves until somebody says it was paid.
/// </summary>
/// <param name="Id">Identifies the bill in events.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="AccountId">The account it is paid from.</param>
/// <param name="EnvelopeId">The envelope it is paid from.</param>
/// <param name="Amount">What it cost last time, or is expected to cost the first time.</param>
/// <param name="FirstDue">When it was first due.</param>
/// <param name="Every">How often it comes.</param>
/// <param name="Settled">How many times it was paid or skipped.</param>
public sealed record Bill(Guid Id, string Name, Guid AccountId, Guid EnvelopeId, Money Amount, DateOnly FirstDue, BillFrequency Every, int Settled = 0)
{
    /// <summary>When it is due next. Counting from the first time keeps a bill for the 31st at the end of every month.</summary>
    /// <exception cref="NotSupportedException">A newer version of the app saved a frequency that this one doesn't know.</exception>
    public DateOnly Due => Every switch
    {
        BillFrequency.Weekly => FirstDue.AddDays(7 * Settled),
        BillFrequency.Fortnightly => FirstDue.AddDays(14 * Settled),
        BillFrequency.Monthly => FirstDue.AddMonths(Settled),
        BillFrequency.Quarterly => FirstDue.AddMonths(3 * Settled),
        BillFrequency.Yearly => FirstDue.AddYears(Settled),
        _ => throw new NotSupportedException($"Unknown frequency {Every}."),
    };
}
