using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Command: from a bank's file to spending by category in one step. It makes the account and the envelopes that are
/// missing, and puts each line in the envelope that its shop had last time, or else the one that the shop is known for.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Says what today is, and makes the IDs.</param>
public sealed class SortBankFile(IEntryReader entries, ILedgerStore ledgers, TimeProvider clock)
{
    /// <summary>
    /// Records every line that the account doesn't have yet or, if any is refused, none of them.
    /// </summary>
    /// <param name="householdId">Whose ledger to change.</param>
    /// <param name="accountId">The account the file is for, or nothing when there is only one or none yet.</param>
    /// <param name="csv">The file.</param>
    /// <param name="moneyOutIsPlus">Whether this file shows money out without a minus, as some credit cards do.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    /// <exception cref="RefusedException">The file can't be read, or it isn't clear which account it is for.</exception>
    public async Task<SortedFile> ExecuteAsync(Guid householdId, Guid? accountId, string csv, bool moneyOutIsPlus, CancellationToken cancellationToken)
    {
        var rows = BankFile.Read(csv, moneyOutIsPlus);
        var known = (await ledgers.LoadAsync(householdId, cancellationToken)).InAccounts(clock.Today());
        // shortcut: reads every entry; limit it to recent years if a household ever has too many.
        var recorded = await entries.ListAsync(householdId, DateOnly.MinValue, DateOnly.MaxValue, cancellationToken);
        var sorted = new SortedFile(0, 0, 0, rows.Max(row => row.Date));

        await ledgers.ChangeAsync(
            householdId,
            ledger =>
            {
                if (ledger.InAccounts(clock.Today()) != known)
                {
                    // The same file sent twice at once would otherwise count twice.
                    throw new RefusedException("Something else was saved at the same moment. Try again.");
                }

                if (ledger.IsExample)
                {
                    ledger.ClearExample();
                    recorded = [];
                }

                var account = accountId ?? OnlyAccount(ledger, rows.Min(row => row.Date));
                var preview = PreviewImport.Preview(ledger, recorded, account, rows, clock);
                var firstDay = rows.Min(row => row.Date);
                var added = preview.Where(row => row.Status is ImportStatus.New && !IsOldLineWithNewDate(row, firstDay)).ToList();
                ImportCommand.Record(ledger, householdId, account, added.ConvertAll(row => Sort(ledger, row)), clock.Today());

                sorted = sorted with
                {
                    Added = added.Count,
                    AlreadyThere = preview.Count(row => row.Status is ImportStatus.AlreadyThere || IsOldLineWithNewDate(row, firstDay)),
                    TooEarly = preview.Count(row => row.Status is ImportStatus.BeforeOpening or ImportStatus.BeforeCorrection),
                };
            },
            cancellationToken);

        return sorted;
    }

    /// <summary>
    /// Whether a line is one that the account already has, which the bank has dated a few days differently since.
    /// This file would show an entry from its own days on that day too, so if it doesn't, the date has changed.
    /// </summary>
    /// <param name="row">The line.</param>
    /// <param name="firstDay">The first day in the file.</param>
    private static bool IsOldLineWithNewDate(ImportPreviewRow row, DateOnly firstDay) => row.SimilarOn >= firstDay;

    private Guid OnlyAccount(Ledger ledger, DateOnly firstDay)
    {
        var open = ledger.Accounts.Where(account => !account.IsClosed).ToList();

        if (open is [var only])
        {
            return only.Id;
        }

        if (open.Count > 1)
        {
            throw new RefusedException("Choose which account this file is for.");
        }

        var id = clock.NewId();
        // The file doesn't say what was in the account before it. Its page has a button to match the bank.
        ledger.OpenAccount(id, "Everyday", Money.Zero, firstDay, clock.Today());

        return id;
    }

    private ImportRow Sort(Ledger ledger, ImportPreviewRow row)
    {
        var bill = row.BillId is { } billId ? new PaidBill(billId, ledger.Bills.Single(each => each.Id == billId).Due) : null;
        var needsEnvelope = row.Amount.IsNegative && bill is null;
        var envelope = needsEnvelope ? row.EnvelopeId ?? EnvelopeFor(ledger, Shop.Of(row.Description).Category, clock) : (Guid?)null;

        return new ImportRow(row.Id, row.Date, row.Amount, row.Description, envelope, Bill: bill);
    }

    /// <summary>The envelope with a category's name, which this makes when there is none.</summary>
    /// <param name="ledger">The household's ledger.</param>
    /// <param name="category">The category.</param>
    /// <param name="clock">Makes the ID.</param>
    internal static Guid EnvelopeFor(Ledger ledger, Category category, TimeProvider clock)
    {
        var there = ledger.Envelopes.FirstOrDefault(envelope => !envelope.IsArchived && envelope.Name.Equals(category.Name, StringComparison.OrdinalIgnoreCase));

        if (there is not null)
        {
            return there.Id;
        }

        var id = clock.NewId();
        ledger.CreateEnvelope(id, category.Name);
        ledger.GroupEnvelope(id, category.Group);

        return id;
    }
}
