namespace BudgetLedger.Application.Ledgers;

/// <summary>
/// Gives the Domain the date and new IDs, which it may not make up itself.
/// </summary>
public static class ClockExtensions
{
    /// <summary>shortcut: everybody lives in Melbourne; store a time zone per household when somebody doesn't.</summary>
    private static readonly TimeZoneInfo Melbourne = TimeZoneInfo.FindSystemTimeZoneById("Australia/Melbourne");

    public static DateOnly Today(this TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Melbourne).DateTime);

    /// <summary>The first moment after a day in Melbourne ends.</summary>
    /// <param name="day">The day.</param>
    public static DateTimeOffset EndOfDay(this DateOnly day)
    {
        var midnight = day.AddDays(1).ToDateTime(TimeOnly.MinValue);

        return new DateTimeOffset(midnight, Melbourne.GetUtcOffset(midnight));
    }

    public static Guid NewId(this TimeProvider clock) => Guid.CreateVersion7(clock.GetUtcNow());
}
