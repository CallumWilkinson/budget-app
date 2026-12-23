using System.Globalization;

namespace BudgetLedger.Application.Entries;

/// <summary>
/// Query: every entry as a CSV file, newest first, so that a household can keep or use its data elsewhere.
/// </summary>
/// <param name="entries">The list of entries, with the names of their accounts and envelopes.</param>
public sealed class ExportEntries(ListEntries entries)
{
    public async Task<string> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        var found = await entries.ExecuteAsync(householdId, DateOnly.MinValue, DateOnly.MaxValue, cancellationToken);
        var lines = found.Select(entry => string.Join(
            ',',
            entry.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            entry.Kind,
            Dollars(entry),
            Text(entry.Description),
            Text(entry.Account),
            Text(entry.ToAccount),
            Text(entry.Envelope)));

        return string.Join("\r\n", lines.Prepend("Date,Kind,Amount,Description,Account,To account,Envelope"));
    }

    private static string Dollars(EntrySummary entry)
    {
        var cents = entry.Kind is EntryKind.Spending ? -entry.Amount.Cents : entry.Amount.Cents;

        return (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Quotes text. A spreadsheet runs text that starts with one of these signs as a formula, and a shop chooses what
    /// it writes on a bank statement, so an apostrophe goes in front to keep it as text.
    /// </summary>
    /// <param name="text">What a person or a bank wrote.</param>
    private static string Text(string? text)
    {
        var safe = text is ['=' or '+' or '-' or '@', ..] ? $"'{text}" : text;

        return $"\"{safe?.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
