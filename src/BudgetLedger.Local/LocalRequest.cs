using System.Text.Json;

namespace BudgetLedger.Local;

/// <summary>
/// What the app's pages ask for.
/// </summary>
/// <param name="Method">The HTTP method, such as POST.</param>
/// <param name="Path">The address after /api/, without the question mark and what follows it.</param>
/// <param name="Query">What follows the question mark.</param>
/// <param name="Json">What was sent, or nothing.</param>
internal sealed record LocalRequest(string Method, string[] Path, string Query, string Json)
{
    public static LocalRequest Read(string method, string address, string json)
    {
        var (path, query) = address.Split('?', 2) is [var before, var after] ? (before, after) : (address, "");

        return new LocalRequest(method, path.Split('/', StringSplitOptions.RemoveEmptyEntries), query, json);
    }

    /// <summary>Reads the ID in an address.</summary>
    /// <param name="id">The part of the address that should be an ID.</param>
    /// <exception cref="UnknownAddressException">It isn't one.</exception>
    public static Guid Id(string id) => Guid.TryParse(id, out var known) ? known : throw new UnknownAddressException();

    /// <summary>Reads what was sent.</summary>
    /// <typeparam name="T">What the address expects.</typeparam>
    /// <exception cref="JsonException">It isn't what the address expects.</exception>
    public T Body<T>() => LocalJson.Read<T>(Json);

    /// <summary>The value of the one thing that follows the question mark.</summary>
    /// <param name="name">What it is called.</param>
    /// <exception cref="FormatException">It isn't there.</exception>
    public string Asked(string name) =>
        Query.StartsWith($"{name}=", StringComparison.Ordinal)
            ? Uri.UnescapeDataString(Query[(name.Length + 1)..].Replace('+', ' '))
            : throw new FormatException($"The address needs {name}.");
}
