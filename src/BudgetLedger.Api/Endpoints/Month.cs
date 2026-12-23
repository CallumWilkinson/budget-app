using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace BudgetLedger.Api.Endpoints;

/// <summary>
/// A month in a web address, such as 2026-12.
/// </summary>
/// <param name="FirstDay">The first day of the month.</param>
public sealed record Month(DateOnly FirstDay)
{
    public static bool TryParse(string? text, [NotNullWhen(true)] out Month? month)
    {
        month = DateOnly.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var firstDay)
            ? new Month(firstDay)
            : null;

        return month is not null;
    }
}
