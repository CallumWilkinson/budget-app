namespace BudgetLedger.Domain;

/// <summary>
/// An amount of Australian dollars, stored as whole cents so arithmetic never rounds.
/// </summary>
/// <param name="Cents">The amount in cents; negative for money owed or overspent.</param>
public readonly record struct Money(long Cents)
{
    public const string Currency = "AUD";

    public static Money Zero { get; } = new(0);

    public bool IsNegative => Cents < 0;

    public static Money FromDollars(decimal dollars)
    {
        var cents = dollars * 100m;

        return cents == decimal.Truncate(cents)
            ? new Money((long)cents)
            : throw new ArgumentException("Amounts must be a whole number of cents.", nameof(dollars));
    }

    public static Money operator +(Money left, Money right) => new(checked(left.Cents + right.Cents));

    public static Money operator -(Money left, Money right) => new(checked(left.Cents - right.Cents));
}
