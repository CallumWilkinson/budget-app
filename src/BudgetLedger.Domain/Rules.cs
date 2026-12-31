namespace BudgetLedger.Domain;

/// <summary>
/// What every part of the ledger shares.
/// </summary>
internal static class Rules
{
    public static DateOnly FirstDayOf(DateOnly date) => new(date.Year, date.Month, 1);

    public static void RefuseWhen(bool broken, string reason)
    {
        if (broken)
        {
            throw new RefusedException(reason);
        }
    }

    public static void CheckAmount(Money amount)
    {
        RefuseWhen(amount.Cents <= 0, "The amount must be more than $0.");
        RefuseWhen(amount.Cents > Ledger.LargestAmount.Cents, "That amount is too large.");
    }

    public static void CheckText(string what, string text, int longest)
    {
        RefuseWhen(text.Length > longest, $"The {what} can't be longer than {longest} characters.");
        RefuseWhen(text.Any(char.IsControl), $"The {what} can't contain line breaks or control characters.");
    }

    public static string NewName(string name, IEnumerable<string> takenNames)
    {
        var trimmed = name.Trim();
        RefuseWhen(trimmed.Length == 0, "The name can't be blank.");
        CheckText("name", trimmed, Ledger.LongestName);
        RefuseWhen(takenNames.Contains(trimmed, StringComparer.OrdinalIgnoreCase), $"There is already one called {trimmed}.");

        return trimmed;
    }
}
