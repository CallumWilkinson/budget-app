using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Query: what a bank's file says, which lines the account already has, and which envelope or bill each is probably for.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Makes the IDs of the rows.</param>
public sealed class PreviewImport(IEntryReader entries, ILedgerStore ledgers, TimeProvider clock)
{
    /// <summary>A bank often dates a purchase a few days after it was made, and people may type it in late.</summary>
    private static readonly int[] DaysApart = [-1, 1, -2, 2, -3, 3];

    /// <summary>A bill may be paid a little early, or late because of a weekend. Less than half a week keeps weekly bills apart.</summary>
    private const int _daysFromDue = 3;

    public async Task<IReadOnlyList<ImportPreviewRow>> ExecuteAsync(Guid householdId, Guid accountId, string csv, bool moneyOutIsPlus, CancellationToken cancellationToken)
    {
        var rows = BankFile.Read(csv, moneyOutIsPlus);
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        // shortcut: reads every entry; limit it to recent years if a household ever has too many.
        var recorded = await entries.ListAsync(householdId, DateOnly.MinValue, DateOnly.MaxValue, cancellationToken);

        return Preview(ledger, recorded, accountId, rows, clock, DateOnly.MinValue, DateOnly.MaxValue);
    }

    /// <summary>Compares a bank's file with what a ledger already has.</summary>
    /// <param name="ledger">The household's ledger.</param>
    /// <param name="recorded">All its entries, newest first.</param>
    /// <param name="accountId">The account the file is for.</param>
    /// <param name="rows">The lines of the file.</param>
    /// <param name="clock">Makes the IDs of the rows.</param>
    /// <param name="similarFrom">The first day to look for the same line on another date.</param>
    /// <param name="similarTo">The last day to look for the same line on another date.</param>
    /// <exception cref="RefusedException">There is no such account.</exception>
    internal static IReadOnlyList<ImportPreviewRow> Preview(Ledger ledger, IReadOnlyList<Entry> recorded, Guid accountId, IReadOnlyList<BankRow> rows, TimeProvider clock, DateOnly similarFrom, DateOnly similarTo)
    {
        var account = ledger.Accounts.SingleOrDefault(each => each.Id == accountId && !each.IsClosed)
            ?? throw new RefusedException("That account doesn't exist or is closed.");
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
        var canMove = MoveShop.CanMove(ledger);
        var lastEnvelopes = recorded
            .Where(entry => entry.EnvelopeId is { } envelopeId && activeEnvelopes.Contains(envelopeId))
            .OrderByDescending(canMove)
            .DistinctBy(entry => Shop.Of(entry.Description).Name, StringComparer.Ordinal)
            .ToDictionary(entry => Shop.Of(entry.Description).Name, entry => entry.EnvelopeId, StringComparer.Ordinal);

        var preview = rows
            .Select(row => new ImportPreviewRow(
                clock.NewId(),
                row.Date,
                row.Amount,
                row.Description,
                StatusOf(row),
                row.Amount.IsNegative ? lastEnvelopes.GetValueOrDefault(Shop.Of(row.Description).Name) : null,
                SimilarOn: null,
                BillId: null))
            .ToList();

        MarkSimilar(preview, alreadyThere.Where(entry => entry.Key.Day >= similarFrom.DayNumber && entry.Key.Day <= similarTo.DayNumber).ToDictionary());
        MarkBills(preview, accountId, ledger.Bills.Where(CanBePaid), (bill, date) => OtherAccountTakes(bill, date, ledger, recorded, accountId));

        return preview;

        bool CanBePaid(Bill bill) =>
            bill.ChangeTo(accountId) != Money.Zero
            && (bill.EnvelopeId is not { } envelopeId || activeEnvelopes.Contains(envelopeId))
            && ledger.HasOpenAccounts(bill);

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

    private static bool OtherAccountTakes(Bill bill, DateOnly date, Ledger ledger, IReadOnlyList<Entry> recorded, Guid accountId)
    {
        var other = ledger.Accounts.SingleOrDefault(account => account.Id != accountId && bill.ChangeTo(account.Id) != Money.Zero);

        // A transfer also changes its other account. That one may have been opened later, or already have the money
        // because somebody made it match the bank since.
        return other is null
            || (date >= other.OpenedOn && !recorded.Any(entry => entry.Kind is EntryKind.Correction && entry.AccountId == other.Id && entry.Date >= date));
    }

    private static void MarkBills(List<ImportPreviewRow> preview, Guid accountId, IEnumerable<Bill> bills, Func<Bill, DateOnly, bool> canBePaidOn)
    {
        var next = bills.ToDictionary(bill => bill.Id);
        var alreadyCounted = new HashSet<int>();

        // Oldest first, because a line can pay the bill that is due after the one an earlier line paid.
        var oldestFirst = Enumerable.Range(0, preview.Count).OrderBy(index => preview[index].Date).ToList();

        // Lines on the day a bill is due come before the ones near it, which may only happen to be for the same amount.
        while (PayNext(daysFromDue: 0) || CountNext(daysFromDue: 0) || PayNext(_daysFromDue) || CountNext(_daysFromDue))
        {
            // Each one that is paid can bring the next due date to another line.
        }

        bool PayNext(int daysFromDue)
        {
            foreach (var index in oldestFirst)
            {
                if (Likely(index, daysFromDue, canBePaid: true) is { } bill)
                {
                    preview[index] = preview[index] with { BillId = bill.Id };
                    next[bill.Id] = bill with { Settled = bill.Settled + 1 };

                    return true;
                }
            }

            return false;
        }

        // A transfer that its other account already has uses up its line, so that no other line is taken for it.
        bool CountNext(int daysFromDue)
        {
            foreach (var index in oldestFirst)
            {
                // The line may instead be for a bill that is due nearby.
                if (Likely(index, daysFromDue, canBePaid: false) is { } transfer && Likely(index, _daysFromDue, canBePaid: true) is null)
                {
                    alreadyCounted.Add(index);
                    next[transfer.Id] = transfer with { Settled = transfer.Settled + 1 };

                    return true;
                }
            }

            return false;
        }

        // The one due first, so that bills for the same amount keep their order.
        Bill? Likely(int index, int daysFromDue, bool canBePaid) =>
            preview[index] is { Status: ImportStatus.New, SimilarOn: null, BillId: null } row && !alreadyCounted.Contains(index)
                ? next.Values
                    .Where(bill => row.Amount == bill.ChangeTo(accountId) && Math.Abs(row.Date.DayNumber - bill.Due.DayNumber) <= daysFromDue && canBePaidOn(bill, row.Date) == canBePaid)
                    .MinBy(bill => bill.Due)
                : null;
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
