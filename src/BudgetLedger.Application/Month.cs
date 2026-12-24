using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace BudgetLedger.Application;

/// <summary>
/// A month in a web address, such as 2026-12.
/// </summary>
/// <param name="FirstDay">The first day of the month.</param>
public sealed record Month(DateOnly FirstDay)
{
    private const int _firstYear = 2000;
    private const int _lastYear = 2999;

    public static bool TryParse(string? text, [NotNullWhen(true)] out Month? month)
    {
        // The limits leave room to count months forwards and backwards without running out of calendar.
        month = DateOnly.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var firstDay)
            && firstDay.Year is >= _firstYear and <= _lastYear
            ? new Month(firstDay)
            : null;

        return month is not null;
    }

    /// <summary>Reads a month, when there is no web framework to do it.</summary>
    /// <param name="text">The month, such as 2026-12.</param>
    /// <exception cref="FormatException">It isn't a month.</exception>
    public static DateOnly FirstDayOf(string text) =>
        TryParse(text, out var month) ? month.FirstDay : throw new FormatException("That isn't a month.");
}
