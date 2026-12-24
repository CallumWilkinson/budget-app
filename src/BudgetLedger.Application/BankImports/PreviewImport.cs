using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Query: what a bank's file says, which lines the account already has, and which envelope each is probably for.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Makes the IDs of the rows.</param>
public sealed class PreviewImport(IEntryReader entries, ILedgerStore ledgers, TimeProvider clock)
{
    /// <summary>A bank often dates a purchase a few days after it was made, and people may type it in late.</summary>
    private static readonly int[] DaysApart = [-1, 1, -2, 2, -3, 3];

    public async Task<IReadOnlyList<ImportPreviewRow>> ExecuteAsync(Guid householdId, Guid accountId, string csv, bool moneyOutIsPlus, CancellationToken cancellationToken)
    {
        var rows = BankFile.Read(csv, moneyOutIsPlus);
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        var account = ledger.Accounts.SingleOrDefault(each => each.Id == accountId && !each.IsClosed)
            ?? throw new RefusedException("That account doesn't exist or is closed.");

        // shortcut: reads every entry; limit it to recent years if a household ever has too many.
        var recorded = await entries.ListAsync(householdId, DateOnly.MinValue, DateOnly.MaxValue, cancellationToken);
        var inAccount = recorded.Where(entry => entry.AccountId == accountId || entry.ToAccountId == accountId).ToList();
        var lastCorrection = inAccount.Where(entry => entry.Kind is EntryKind.Correction).Max(entry => (DateOnly?)entry.Date);
        // A correction stands for any number of the bank's lines, so it can't be matched with one.
        var alreadyThere = inAccount
            .Where(entry => entry.Kind is not EntryKind.Correction)
            // A purchase that was split between envelopes is one line at the bank, even while only some parts have a new date.
            .GroupBy(entry => entry.SplitId ?? entry.Id)
            .GroupBy(purchase => (Day: purchase.Max(part => part.Date.DayNumber), Amount: purchase.Select(part => ChangeTo(accountId, part)).Aggregate((total, part) => total + part)))
            .ToDictionary(same => same.Key, same => same.Count());
        var activeEnvelopes = ledger.Envelopes.Where(envelope => !envelope.IsArchived).Select(envelope => envelope.Id).ToHashSet();
        var lastEnvelopes = recorded
            .Where(entry => entry.EnvelopeId is { } envelopeId && activeEnvelopes.Contains(envelopeId))
            .DistinctBy(entry => entry.Description, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(entry => entry.Description, entry => entry.EnvelopeId, StringComparer.OrdinalIgnoreCase);

        var preview = rows
            .Select(row => new ImportPreviewRow(
                clock.NewId(),
                row.Date,
                row.Amount,
                row.Description,
                StatusOf(row),
                row.Amount.IsNegative ? lastEnvelopes.GetValueOrDefault(row.Description) : null,
                SimilarOn: null))
            .ToList();

        MarkSimilar(preview, alreadyThere);

        return preview;

        ImportStatus StatusOf(BankRow row)
        {
            if (row.Date < account.OpenedOn)
            {
                return ImportStatus.BeforeOpening;
            }

            if (TakeEntry(alreadyThere, row.Date.DayNumber, row.Amount))
            {
                return ImportStatus.AlreadyThere;
            }

            return row.Date <= lastCorrection ? ImportStatus.BeforeCorrection : ImportStatus.New;
        }
    }

    private static void MarkSimilar(List<ImportPreviewRow> preview, Dictionary<(int Day, Money Amount), int> unmatched)
    {
        // Every line has had its chance at an entry on its own day, so each entry that is left goes to the nearest line.
        foreach (var days in DaysApart)
        {
            for (var index = 0; index < preview.Count; index++)
            {
                var row = preview[index];
                var day = row.Date.DayNumber + days;

                if (row is { Status: ImportStatus.New, SimilarOn: null } && TakeEntry(unmatched, day, row.Amount))
                {
                    preview[index] = row with { SimilarOn = DateOnly.FromDayNumber(day) };
                }
            }
        }
    }

    private static bool TakeEntry(Dictionary<(int Day, Money Amount), int> unmatched, int day, Money amount)
    {
        // Two coffees on one day are two entries, so each entry accounts for only one line.
        var count = unmatched.GetValueOrDefault((day, amount));
        unmatched[(day, amount)] = count - 1;

        return count > 0;
    }

    private static Money ChangeTo(Guid accountId, Entry entry)
    {
        var isMoneyIn = entry.Kind is EntryKind.Income or EntryKind.Refund || entry.ToAccountId == accountId;

        return isMoneyIn ? entry.Amount : Money.Zero - entry.Amount;
    }
}
