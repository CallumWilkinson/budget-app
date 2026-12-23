using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;

namespace BudgetLedger.Architecture.Tests;

/// <summary>
/// One member for each thing the Domain must not use, and two that it may. Proves that the search in <see cref="ForbiddenUse"/> works.
/// </summary>
internal static class ForbiddenUseSamples
{
    public const double DoubleConstant = 1.5;

    public static decimal AllowedDecimal(decimal dollars, DateOnly date) => dollars * 100m * date.Day;

    public static DateTimeOffset AllowedExplicitOffset(DateTime time) => new(time, TimeSpan.Zero);

    public static DateTime DateTimeNow() => DateTime.Now;

    public static DateTime DateTimeUtcNow() => DateTime.UtcNow;

    public static DateTime DateTimeToday() => DateTime.Today;

    public static DateTimeOffset DateTimeOffsetNow() => DateTimeOffset.Now;

    public static DateTimeOffset DateTimeOffsetUtcNow() => DateTimeOffset.UtcNow;

    public static DateTimeOffset InjectedClock(TimeProvider clock) => clock.GetUtcNow();

    public static long ElapsedTime() => Stopwatch.GetTimestamp();

    public static long TickCount() => Environment.TickCount64;

    public static TimeZoneInfo MachineTimeZone() => TimeZoneInfo.Local;

    public static DateTimeOffset MachineLocalTime(DateTimeOffset time) => time.ToLocalTime();

    public static DateTime MachineLocalDateTime(DateTimeOffset time) => time.LocalDateTime;

    public static DateTime AssumedLocalDateTime(DateTime time) => time.ToUniversalTime();

    public static DateTimeOffset AssumedLocalOffset(DateTime time) => new(time);

    public static DateTimeOffset AssumedLocalText(string time) => DateTimeOffset.Parse(time, CultureInfo.InvariantCulture);

    public static bool AssumedLocalTextTried(string time) => DateTimeOffset.TryParse(time, CultureInfo.InvariantCulture, out _);

    public static DateTime AssumedLocalConversion(DateTime time) => TimeZoneInfo.ConvertTimeToUtc(time);

    public static int RandomNumber(Random random) => random.Next();

    public static int SecureRandomNumber() => RandomNumberGenerator.GetInt32(10);

    public static Guid RandomId() => Guid.NewGuid();

    public static Guid RandomTimeOrderedId() => Guid.CreateVersion7();

    public static IEnumerable<int> RandomOrder(IEnumerable<int> numbers) => numbers.Shuffle();

    public static int RandomTextHash(string text) => text.GetHashCode(StringComparison.Ordinal);

    public static int RandomTextHashFromComparer(string text) => StringComparer.Ordinal.GetHashCode(text);

    public static int RandomObjectHash(object value) => value.GetHashCode();

    public static int RandomCombinedHash(long cents) => HashCode.Combine(cents);

    public static int RandomImmutableDictionaryOrder(ImmutableDictionary<string, long> balances) => balances.Count;

    public static int RandomImmutableSetOrder(ImmutableHashSet<string> names) => names.Count;

    public static int RandomFrozenSetOrder(FrozenSet<string> names) => names.Count;

    public static int RandomConcurrentDictionaryOrder(ConcurrentDictionary<string, long> balances) => balances.Count;

    public static bool FileRead(string path) => File.Exists(path);

    public static double DoubleReturned(long cents) => cents;

    public static void FloatAccepted(float dollars) => _ = dollars;

    public static void HalfAccepted(Half dollars) => _ = dollars;

    public static long DoubleLiteral(bool isWeekend) => (long)(isWeekend ? 1.5 : 2.5);

    public static long DoubleDivision(long cents, long parts) => (long)((double)cents / parts);

    public static long DoubleFromLibrary(long cents) => (long)Math.Sqrt(cents);

    public static int DoubleInsideGeneric() => new List<double>().Count;
}
