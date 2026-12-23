using System.Reflection;
using Mono.Cecil;

namespace BudgetLedger.Architecture.Tests;

/// <summary>
/// A place where compiled code uses the clock, randomness, files or floating point.
/// Reading compiled code also catches uses that a search of the source can miss, such as <c>cents * 1.5</c> or <c>Math.Sqrt(cents)</c>.
/// </summary>
/// <param name="Type">The full name of the type that holds the member.</param>
/// <param name="Member">The method or field at fault.</param>
/// <param name="Uses">The compiled instruction or signature that names the forbidden thing.</param>
internal sealed record ForbiddenUse(string Type, string Member, string Uses)
{
    private static readonly string[] Forbidden =
    [
        // The clock.
        "System.DateTime::get_Now",
        "System.DateTime::get_UtcNow",
        "System.DateTime::get_Today",
        "System.DateTimeOffset::get_Now",
        "System.DateTimeOffset::get_UtcNow",
        "System.TimeProvider",
        "System.Diagnostics.Stopwatch",
        "System.Environment::get_TickCount",

        // The machine's time zone, including where .NET assumes it because no offset was given.
        "System.TimeZoneInfo::get_Local",
        "::ToLocalTime",
        "::get_LocalDateTime",
        "System.DateTime::ToUniversalTime",
        "System.DateTimeOffset::.ctor(System.DateTime)",
        "System.DateTimeOffset::Parse",
        "System.DateTimeOffset::TryParse",
        "System.TimeZoneInfo::ConvertTimeToUtc(System.DateTime)",

        // Randomness. Hash codes of text, and any from HashCode, differ each time the app starts, and these
        // collections can list their entries in hash code order; the sorted and plain ones are fine. The hash codes records generate for lookups are allowed.
        "System.Random",
        "System.Security.Cryptography.RandomNumberGenerator",
        "System.Guid::NewGuid",
        "System.Guid::CreateVersion7",
        "System.Linq.Enumerable::Shuffle",
        "System.String::GetHashCode",
        "System.StringComparer::GetHashCode",
        "System.Object::GetHashCode",
        "System.HashCode",
        "System.Collections.Immutable.ImmutableDictionary",
        "System.Collections.Immutable.ImmutableHashSet",
        "System.Collections.Frozen.",
        "System.Collections.Concurrent.ConcurrentDictionary",

        // Files.
        "System.IO.",

        // Floating point: the types, then the instructions that load a literal or convert a number.
        "System.Double",
        "System.Single",
        "System.Half",
        "ldc.r",
        "conv.r",
    ];

    public static IReadOnlyList<ForbiddenUse> FindIn(Assembly assembly)
    {
        // shortcut: the compiler works out sums of constants itself, so (long)(19.99 * 100) isn't seen here;
        // check the source for floating-point literals if one ever gets past the tests.
        using var module = ModuleDefinition.ReadModule(assembly.Location);

        return module.GetTypes()
            .SelectMany(type => type.Fields.Select(field => new ForbiddenUse(type.FullName, field.Name, field.FullName))
                .Concat(type.Methods.SelectMany(method => Describe(method).Select(uses => new ForbiddenUse(type.FullName, method.Name, uses)))))
            .Where(use => Forbidden.Any(forbidden => use.Uses.Contains(forbidden, StringComparison.Ordinal)))
            .ToList();
    }

    private static IEnumerable<string> Describe(MethodDefinition method) =>
        method.HasBody
            ? method.Body.Instructions.Select(instruction => instruction.ToString()).Prepend(method.FullName)
            : [method.FullName];
}
