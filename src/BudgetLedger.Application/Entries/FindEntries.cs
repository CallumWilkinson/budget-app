using System.Globalization;

namespace BudgetLedger.Application.Entries;

/// <summary>
/// Query: the newest entries from any month whose description, account, envelope or amount has some text in it.
/// </summary>
/// <param name="entries">The list of entries, with the names of their accounts and envelopes.</param>
public sealed class FindEntries(ListEntries entries)
{
    public const int Most = 100;

    public async Task<IReadOnlyList<EntrySummary>> ExecuteAsync(Guid householdId, string text, CancellationToken cancellationToken)
    {
        var all = await entries.ExecuteAsync(householdId, DateOnly.MinValue, DateOnly.MaxValue, cancellationToken);

        return all
            .Where(entry => WordsIn(entry).Any(words => words?.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase) == true))
            .Take(Most)
            .ToList();
    }

    private static string?[] WordsIn(EntrySummary entry)
    {
        // The amount as the app shows it, with and without the comma.
        var sign = entry.Kind is EntryKind.Spending || entry.Amount.IsNegative ? "-" : "";
        var dollars = Math.Abs(entry.Amount.Cents / 100m);

        return
        [
            entry.Description,
            entry.Account,
            entry.ToAccount,
            entry.Envelope,
            sign + dollars.ToString("$0.00", CultureInfo.InvariantCulture),
            sign + dollars.ToString("$#,0.00", CultureInfo.InvariantCulture),
        ];
    }
}
