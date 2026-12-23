namespace BudgetLedger.Domain;

/// <summary>
/// How often a bill comes. Saved as a number, so the numbers can't change.
/// </summary>
public enum BillFrequency
{
    Weekly = 0,
    Fortnightly = 1,
    Monthly = 2,
    Quarterly = 3,
    Yearly = 4,
}
