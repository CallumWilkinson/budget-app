namespace BudgetLedger.Domain;

/// <summary>
/// An amount of Australian dollars, stored as whole cents so arithmetic never rounds.
/// </summary>
public readonly record struct Money(long Cents)
{
    public const string Currency = "AUD";

    public static Money Zero { get; } = new(0);

    public bool IsNegative => Cents < 0;
}
