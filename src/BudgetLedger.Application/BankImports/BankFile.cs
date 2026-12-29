using System.Globalization;
using BudgetLedger.Domain;
using Microsoft.VisualBasic.FileIO;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Reads the CSV files that banks let people download. Banks agree on neither the columns nor whether to name them,
/// so this looks for the ones it needs. When a file doesn't make clear which amounts are money out, it is refused:
/// a guess could turn spending into income.
/// </summary>
public static class BankFile
{
    public const int MostRows = 2000;

    private const int _mostCharacters = 1_000_000;
    private const int _mostColumns = 100;

    private static readonly string[] DateFormats = ["d/M/yyyy", "d/M/yy", "yyyy-M-d", "d-M-yyyy", "d MMM yyyy", "d MMM yy", "d-MMM-yyyy", "d-MMM-yy", "yyyyMMdd"];

    /// <summary>
    /// Reads the transactions in a file.
    /// </summary>
    /// <param name="csv">The file.</param>
    /// <param name="moneyOutIsPlus">Whether the household says that this file shows money out without a minus, as some credit cards do.</param>
    public static IReadOnlyList<BankRow> Read(string csv, bool moneyOutIsPlus = false)
    {
        // The parser is slow when a quote is never closed, so this keeps it away from huge files.
        RefuseWhen(csv.Length > _mostCharacters || csv.Count(letter => letter == '\n') > 2 * MostRows, $"That file is too big. Download up to {MostRows} transactions at a time from your bank.");
        var lines = Split(csv);
        RefuseWhen(lines.Count == 0, "That file is empty.");
        RefuseWhen(lines.Any(cells => cells.Length > _mostColumns), "That file has too many columns to be from a bank.");

        var hasNames = lines[0].All(cell => ReadDate(cell) is null);
        var rows = lines.Skip(hasNames ? 1 : 0).ToList();
        RefuseWhen(rows.Count > MostRows, $"That file is too big. Download up to {MostRows} transactions at a time from your bank.");

        var columns = hasNames ? ColumnsByName(lines[0]) : ColumnsByLooks(rows);
        RefuseWhen(columns.Date < 0 || columns.Description < 0 || columns.Amount < 0, "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.");

        var transactions = rows.Select(cells => ReadRow(cells, columns)).Where(row => row.Amount != Money.Zero).ToList();
        RefuseWhen(transactions.Count == 0, "That file has no transactions in it.");

        // A file that has a column for money out already says which is which.
        if (columns.MoneyOut is null && moneyOutIsPlus)
        {
            return transactions.ConvertAll(row => row with { Amount = Money.Zero - row.Amount });
        }

        RefuseWhen(columns.MoneyOut is null && !HasSigns(rows, columns.Amount), "None of the amounts in that file has a plus or minus, so it isn't clear which are money out.");

        return transactions;
    }

    private static List<string[]> Split(string csv)
    {
        using var parser = new TextFieldParser(new StringReader(csv)) { HasFieldsEnclosedInQuotes = true };
        parser.SetDelimiters(",");
        var lines = new List<string[]>();

        try
        {
            while (!parser.EndOfData)
            {
                var cells = parser.ReadFields()!;

                // The parser skips an empty line, but a spreadsheet saves one as nothing but commas.
                if (cells.Any(cell => cell.Length > 0))
                {
                    lines.Add(cells);
                }
            }
        }
        catch (MalformedLineException)
        {
            throw CannotRead(parser.ErrorLine);
        }

        return lines;
    }

    private static Columns ColumnsByName(string[] names)
    {
        var moneyOut = Named("debit", "withdrawal");
        var moneyIn = Named("credit", "deposit");
        var amount = Named("amount").Except(moneyOut).Except(moneyIn).ToList();
        RefuseWhen(moneyOut.Count > 1 || moneyIn.Count > 1 || amount.Count > 1, "It isn't clear which column of that file has the amounts.");

        var date = Named("date").DefaultIfEmpty(-1).First();
        var description = Named("description", "narrat", "details").DefaultIfEmpty(-1).First();

        if (moneyOut is [var paid] && moneyIn is [var received] && paid != received)
        {
            return new Columns(date, description, received, paid);
        }

        // A single column called something like "Debit/Credit" holds money both ways, told apart by a minus.
        return new Columns(date, description, moneyOut.Intersect(moneyIn).Concat(amount).DefaultIfEmpty(-1).First(), null);

        List<int> Named(params string[] words) =>
            Enumerable.Range(0, names.Length)
                .Where(column => words.Any(word => names[column].Contains(word, StringComparison.OrdinalIgnoreCase)))
                .ToList();
    }

    private static Columns ColumnsByLooks(List<string[]> rows)
    {
        // Numbers before the date are account numbers. After it come the amount and perhaps the balance.
        var first = rows[0];
        var date = Array.FindIndex(first, cell => ReadDate(cell) is not null);
        var description = Array.FindIndex(first, date + 1, cell => cell.Any(char.IsLetter));
        var money = Enumerable.Range(date + 1, first.Length - date - 1)
            .Where(column => rows.Any(cells => ReadMoney(Cell(cells, column)) is not null))
            .ToList();
        RefuseWhen(money.Count > 2, "It isn't clear which column of that file has the amounts. It needs a first line that names its columns, such as Date, Description, Debit, Credit.");

        return new Columns(date, description, money.DefaultIfEmpty(-1).First(), null);
    }

    private static bool HasSigns(List<string[]> rows, int column) => rows.Any(cells => Bare(Cell(cells, column)) is ['-' or '+' or '(', ..]);

    private static BankRow ReadRow(string[] cells, Columns columns)
    {
        var date = ReadDate(Cell(cells, columns.Date));
        var amount = columns.MoneyOut is { } moneyOut
            ? ReadInOrOut(Cell(cells, columns.Amount), Cell(cells, moneyOut))
            : ReadMoney(Cell(cells, columns.Amount));

        return date is null || amount is null
            ? throw CannotRead(string.Join(',', cells))
            : new BankRow(date.Value, amount.Value, Tidy(Cell(cells, columns.Description)));
    }

    private static string Cell(string[] cells, int column) => column < cells.Length ? cells[column] : "";

    /// <summary>Reads two columns, of which only one is filled in. Some banks write money out with a minus and some don't.</summary>
    /// <param name="moneyIn">The credit column.</param>
    /// <param name="moneyOut">The debit column.</param>
    private static Money? ReadInOrOut(string moneyIn, string moneyOut)
    {
        var received = ReadMoney(moneyIn.Length == 0 ? "0" : moneyIn);
        var paid = ReadMoney(moneyOut.Length == 0 ? "0" : moneyOut);

        return (received, paid) switch
        {
            // Perhaps the amount is in a column that this doesn't know about, such as cheques.
            _ when moneyIn.Length + moneyOut.Length == 0 => null,
            ({ Cents: >= 0 }, { Cents: 0 }) => received,
            ({ Cents: 0 }, { } spent) => new Money(-Math.Abs(spent.Cents)),
            _ => null,
        };
    }

    private static DateOnly? ReadDate(string text) =>
        DateOnly.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private static Money? ReadMoney(string text)
    {
        const NumberStyles Styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands | NumberStyles.AllowParentheses;

        return decimal.TryParse(Bare(text), Styles, CultureInfo.InvariantCulture, out var dollars)
            && Math.Abs(dollars) <= Ledger.LargestAmount.Cents / 100m
            && decimal.Round(dollars, 2) == dollars
                ? Money.FromDollars(dollars)
                : null;
    }

    /// <summary>An amount without its dollar sign and spaces, because some banks put the minus after them.</summary>
    /// <param name="amount">What the bank wrote.</param>
    private static string Bare(string amount) => amount.Replace("$", "", StringComparison.Ordinal).Replace(" ", "", StringComparison.Ordinal);

    /// <summary>Banks pad descriptions with runs of spaces, and some are longer than the ledger accepts.</summary>
    /// <param name="description">What the bank wrote.</param>
    private static string Tidy(string description)
    {
        var words = string.Concat(description.Select(letter => char.IsControl(letter) ? ' ' : letter)).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return Shorten(string.Join(' ', words), Ledger.LongestDescription);
    }

    private static string Shorten(string text, int length) => text.Length <= length ? text : text[..length];

    private static RefusedException CannotRead(string line) => new($"This line of the file can't be read: {Shorten(line, 100)}");

    private static void RefuseWhen(bool broken, string reason)
    {
        if (broken)
        {
            throw new RefusedException(reason);
        }
    }

    /// <summary>
    /// Where to find each part of a row, or -1 when it wasn't found.
    /// </summary>
    /// <param name="Date">The date column.</param>
    /// <param name="Description">The description column.</param>
    /// <param name="Amount">The amount column, or the money in column when money out has its own.</param>
    /// <param name="MoneyOut">The money out column, for banks that have one.</param>
    private sealed record Columns(int Date, int Description, int Amount, int? MoneyOut);
}
