using BudgetLedger.Application.Addresses;

namespace BudgetLedger.Local;

/// <summary>
/// What the app's pages ask for.
/// </summary>
/// <param name="Method">The HTTP method, such as POST.</param>
/// <param name="Path">The address after /api/, without the question mark and what follows it.</param>
/// <param name="Query">What follows the question mark.</param>
internal sealed record LocalRequest(string Method, string[] Path, string Query)
{
    public static LocalRequest Read(string method, string address)
    {
        var (path, query) = address.Split('?', 2) is [var before, var after] ? (before, after) : (address, "");

        return new LocalRequest(method, WordsOf(path), query);
    }

    /// <summary>Finds what was asked for. Words win from names, so that entries/find isn't taken for a month.</summary>
    /// <param name="addresses">Everything that can be asked for.</param>
    /// <exception cref="UnknownAddressException">It isn't there.</exception>
    public Address FindIn(IEnumerable<Address> addresses) =>
        addresses.Where(IsFor).MinBy(address => WordsOf(address.Path).Count(IsName)) ?? throw new UnknownAddressException();

    public Asked AskedOf(Address address)
    {
        var names = WordsOf(address.Path).Select(word => word.Trim('{', '}').Split(':')[0]).ToList();

        return new Asked(Household.Id, name => Path[names.IndexOf(name)], InQuery, CancellationToken.None);
    }

    private bool IsFor(Address address)
    {
        var words = WordsOf(address.Path);

        return string.Equals(address.Method, Method, StringComparison.Ordinal) && words.Length == Path.Length && words.Zip(Path).All(pair => Fits(pair.First, pair.Second));
    }

    private static bool Fits(string word, string found) =>
        IsName(word) ? !word.EndsWith(":guid}", StringComparison.Ordinal) || Guid.TryParse(found, out _) : string.Equals(word, found, StringComparison.Ordinal);

    private static bool IsName(string word) => word.StartsWith('{');

    private static string[] WordsOf(string path) => path.Split('/', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The value of the one thing that follows the question mark.</summary>
    /// <param name="name">What it is called.</param>
    private string? InQuery(string name) =>
        Query.StartsWith($"{name}=", StringComparison.Ordinal) ? Uri.UnescapeDataString(Query[(name.Length + 1)..].Replace('+', ' ')) : null;
}
