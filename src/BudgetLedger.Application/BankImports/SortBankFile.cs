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
    private static readonly DateOnly LongAgo = new(2000, 1, 1);

    /// <summary>
    /// Records every line that the account doesn't have yet or, if any is refused, none of them.
    /// </summary>
    /// <param name="householdId">Whose ledger to change.</param>
    /// <param name="accountId">The account the file is for, or nothing when there is only one or none yet.</param>
    /// <param name="csv">The file.</param>
    /// <param name="moneyOutIsPlus">Whether this file shows money out without a minus, as some credit cards do, when somebody said so.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    /// <exception cref="RefusedException">The file can't be read, or it isn't clear which account it is for.</exception>
    public async Task<SortedFile> ExecuteAsync(Guid householdId, Guid? accountId, string csv, bool? moneyOutIsPlus, CancellationToken cancellationToken)
    {
        var rows = BankFile.Read(csv, moneyOutIsPlus ?? false);
        var known = Totals(await ledgers.LoadAsync(householdId, cancellationToken));
        // shortcut: reads every entry; limit it to recent years if a household ever has too many.
        var recorded = await entries.ListAsync(householdId, DateOnly.MinValue, DateOnly.MaxValue, cancellationToken);
        var (firstDay, lastDay) = (rows.Min(row => row.Date), rows.Max(row => row.Date));
        var sorted = new SortedFile(0, 0, 0, lastDay);

        if (moneyOutIsPlus is null && rows.Count(row => !row.Amount.IsNegative) * 2 > rows.Count)
        {
            throw new RefusedException("Most of this file looks like money coming in. Choose how it shows money out, then try again.");
        }

        await ledgers.ChangeAsync(
            householdId,
            ledger =>
            {
                if (!Totals(ledger).SequenceEqual(known))
                {
                    // The same file sent twice at once would otherwise count twice.
                    throw new RefusedException("Something else was saved at the same moment. Try again.");
                }

                if (ledger.IsExample)
                {
                    ledger.ClearExample();
                    recorded = [];
                }

                var account = accountId ?? OnlyAccount(ledger, firstDay);
                // This file shows every entry from its own days. One that is there on another day has a new date since.
                var preview = PreviewImport.Preview(ledger, recorded, account, rows, clock, firstDay, lastDay);
                var added = preview.Where(row => row is { Status: ImportStatus.New, SimilarOn: null }).ToList();
                ImportCommand.Record(ledger, householdId, account, added.ConvertAll(row => Sort(ledger, row)), clock.Today());

                sorted = sorted with
                {
                    Added = added.Count,
                    AlreadyThere = preview.Count(row => row.Status is ImportStatus.AlreadyThere || row.SimilarOn is not null),
                    TooEarly = preview.Count(row => row.Status is ImportStatus.BeforeOpening or ImportStatus.BeforeCorrection),
                };
            },
            cancellationToken);

        return sorted;
    }

    /// <summary>Changes with every line, even when what came in and what went out are the same.</summary>
    /// <param name="ledger">The household's ledger.</param>
    private List<long> Totals(Ledger ledger) =>
        [ledger.Unassigned(clock.Today()).Cents, .. ledger.Accounts.Select(account => ledger.AccountBalance(account.Id).Cents), ledger.Bills.Sum(bill => bill.Settled)];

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
        // The file doesn't say what was in the account before it. The budget page asks.
        // Opened long ago, so that an older file still fits.
        ledger.OpenAccount(id, "Everyday", Money.Zero, firstDay < LongAgo ? firstDay : LongAgo, clock.Today());

        return id;
    }

    private ImportRow Sort(Ledger ledger, ImportPreviewRow row)
    {
        var bill = row.BillId is { } billId ? new PaidBill(billId, ledger.Bills.Single(each => each.Id == billId).Due) : null;
        var needsEnvelope = row.Amount.IsNegative && bill is null;
        var envelope = needsEnvelope ? row.EnvelopeId ?? EnvelopeFor(ledger, Shop.Of(row.Description).Category, clock) : (Guid?)null;

        return new ImportRow(row.Id, row.Date, row.Amount, row.Description, envelope, Bill: bill);
    }

    /// <summary>Whether a bank file made an account, going by the day it was opened, which nobody is likely to choose.</summary>
    /// <param name="account">The account.</param>
    internal static bool Made(Account account) => account.OpenedOn == LongAgo;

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
