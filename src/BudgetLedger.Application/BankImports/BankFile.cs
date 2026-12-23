using System.Globalization;
using BudgetLedger.Domain;
using Microsoft.VisualBasic.FileIO;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Reads the CSV files that banks let people download. Banks agree on neither the columns nor whether to name them,
/// so this looks for the ones it needs.
/// </summary>
public static class BankFile
{
    public const int MostRows = 2000;

    private static readonly string[] DateFormats = ["d/M/yyyy", "d/M/yy", "yyyy-M-d", "d-M-yyyy", "d MMM yyyy", "d MMM yy", "d-MMM-yyyy", "d-MMM-yy", "yyyyMMdd"];

    public static IReadOnlyList<BankRow> Read(string csv)
    {
        var lines = Split(csv);
        RefuseWhen(lines.Count == 0, "That file is empty.");

        var hasNames = lines[0].Cells.All(cell => ReadDate(cell) is null);
        var columns = hasNames ? ColumnsByName(lines[0].Cells) : ColumnsByLooks(lines[0].Cells);
        var rows = lines.Skip(hasNames ? 1 : 0).ToList();
        RefuseWhen(rows.Count > MostRows, $"That file has more than {MostRows} lines. Download a shorter period from your bank.");

        return rows
            .Select(line => ReadRow(line, columns))
            .Where(row => row.Amount != Money.Zero)
            .ToList();
    }

    private static List<Line> Split(string csv)
    {
        using var parser = new TextFieldParser(new StringReader(csv)) { HasFieldsEnclosedInQuotes = true };
        parser.SetDelimiters(",");
        var lines = new List<Line>();

        while (!parser.EndOfData)
        {
            var number = parser.LineNumber;

            try
            {
                lines.Add(new Line(number, parser.ReadFields()!));
            }
            catch (MalformedLineException)
            {
                throw CannotRead(number);
            }
        }

        return lines;
    }

    private static Columns ColumnsByName(string[] names)
    {
        var date = Named("date");
        var description = Named("description", "narrative", "details");
        var moneyOut = Named("debit", "withdrawal");
        var moneyIn = Named("credit", "deposit");
        var amount = Named("amount");

        RefuseWhen(
            date < 0 || description < 0 || ((moneyOut < 0 || moneyIn < 0) && amount < 0),
            "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.");

        return moneyOut >= 0 && moneyIn >= 0
            ? new Columns(date, description, moneyIn, moneyOut)
            : new Columns(date, description, amount, null);

        int Named(params string[] words) =>
            Array.FindIndex(names, name => words.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    private static Columns ColumnsByLooks(string[] cells)
    {
        var date = Array.FindIndex(cells, cell => ReadDate(cell) is not null);
        var amount = Array.FindIndex(cells, cell => ReadMoney(cell) is not null && ReadDate(cell) is null);
        var description = Array.FindIndex(cells, cell => cell.Any(char.IsLetter) && ReadDate(cell) is null);
        RefuseWhen(amount < 0 || description < 0, "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.");

        return new Columns(date, description, amount, null);
    }

    private static BankRow ReadRow(Line line, Columns columns)
    {
        var date = ReadDate(Cell(columns.Date));
        var amount = columns.MoneyOut is { } moneyOut ? ReadInOrOut(Cell(columns.Amount), Cell(moneyOut)) : ReadMoney(Cell(columns.Amount));

        return date is null || amount is null
            ? throw CannotRead(line.Number)
            : new BankRow(date.Value, amount.Value, Tidy(Cell(columns.Description)));

        string Cell(int column) => column < line.Cells.Length ? line.Cells[column] : "";
    }

    /// <summary>Reads two columns, of which only one is filled in. Some banks write money out with a minus and some don't.</summary>
    /// <param name="moneyIn">The credit column.</param>
    /// <param name="moneyOut">The debit column.</param>
    private static Money? ReadInOrOut(string moneyIn, string moneyOut)
    {
        var received = ReadMoney(moneyIn.Length == 0 ? "0" : moneyIn);
        var paid = ReadMoney(moneyOut.Length == 0 ? "0" : moneyOut);

        return received is null || paid is null ? null : new Money(Math.Abs(received.Value.Cents) - Math.Abs(paid.Value.Cents));
    }

    private static DateOnly? ReadDate(string text) =>
        DateOnly.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private static Money? ReadMoney(string text)
    {
        var plain = text.Replace("$", "", StringComparison.Ordinal).Replace(" ", "", StringComparison.Ordinal);
        const NumberStyles Styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands | NumberStyles.AllowParentheses;

        return decimal.TryParse(plain, Styles, CultureInfo.InvariantCulture, out var dollars)
            && Math.Abs(dollars) <= Ledger.LargestAmount.Cents / 100m
            && decimal.Round(dollars, 2) == dollars
                ? Money.FromDollars(dollars)
                : null;
    }

    /// <summary>Banks pad descriptions with runs of spaces, and some are longer than the ledger accepts.</summary>
    /// <param name="description">What the bank wrote.</param>
    private static string Tidy(string description)
    {
        var words = description.Split([.. description.Where(char.IsControl), ' '], StringSplitOptions.RemoveEmptyEntries);
        var tidy = string.Join(' ', words);

        return tidy.Length <= Ledger.LongestDescription ? tidy : tidy[..Ledger.LongestDescription];
    }

    private static RefusedException CannotRead(long lineNumber) =>
        new($"Line {lineNumber} of that file can't be read. It needs a date and an amount.");

    private static void RefuseWhen(bool broken, string reason)
    {
        if (broken)
        {
            throw new RefusedException(reason);
        }
    }

    private sealed record Line(long Number, string[] Cells);

    /// <summary>
    /// Where to find each part of a row.
    /// </summary>
    /// <param name="Date">The date column.</param>
    /// <param name="Description">The description column.</param>
    /// <param name="Amount">The amount column, or the money in column when money out has its own.</param>
    /// <param name="MoneyOut">The money out column, for banks that have one.</param>
    private sealed record Columns(int Date, int Description, int Amount, int? MoneyOut);
}
