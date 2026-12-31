using System.Globalization;

namespace BudgetLedger.Application.Addresses;

/// <summary>
/// Who asked, and what was in the address.
/// </summary>
/// <param name="HouseholdId">Whose budget it is about.</param>
/// <param name="InPath">Finds what stands in the path for a name, such as "id".</param>
/// <param name="InQuery">Finds what follows the question mark for a name, or null when it isn't there.</param>
/// <param name="Cancellation">Stops the work when the request is abandoned.</param>
public sealed record Asked(Guid HouseholdId, Func<string, string> InPath, Func<string, string?> InQuery, CancellationToken Cancellation)
{
    private const int _firstYear = 2000;
    private const int _lastYear = 2999;

    internal Guid Id(string name = "id") => Guid.Parse(InPath(name));

    /// <summary>The first day of a month in the path, such as 2026-12.</summary>
    /// <param name="name">What the month is called there.</param>
    /// <exception cref="FormatException">It isn't a month.</exception>
    internal DateOnly Month(string name = "month")
    {
        var firstDay = DateOnly.ParseExact(InPath(name), "yyyy-MM", CultureInfo.InvariantCulture);

        // The limits leave room to count months forwards and backwards without running out of calendar.
        return firstDay.Year is >= _firstYear and <= _lastYear ? firstDay : throw new FormatException("That month is too far away.");
    }

    /// <summary>A day in the path.</summary>
    /// <param name="name">What the day is called there.</param>
    /// <exception cref="FormatException">It isn't a day.</exception>
    internal DateOnly Day(string name) => DateOnly.Parse(InPath(name), CultureInfo.InvariantCulture);

    /// <summary>A word that has to follow the question mark.</summary>
    /// <param name="name">What it is called there.</param>
    /// <exception cref="FormatException">It isn't there.</exception>
    internal string Query(string name) => InQuery(name) ?? throw new FormatException($"The address needs {name}.");
}
