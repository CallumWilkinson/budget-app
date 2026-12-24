using System.Security.Cryptography;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

public sealed class ImportCommand(ILedgerStore ledgers, TimeProvider clock)
{
    /// <summary>
    /// Records every row or, if any is refused, none of them.
    /// </summary>
    /// <param name="householdId">Whose ledger to change.</param>
    /// <param name="accountId">The account the bank's file is for.</param>
    /// <param name="rows">What to record.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    /// <exception cref="RefusedException">There are too many rows, or one breaks a rule.</exception>
    public Task ExecuteAsync(Guid householdId, Guid accountId, IReadOnlyList<ImportRow> rows, CancellationToken cancellationToken)
    {
        if (rows.Count > BankFile.MostRows)
        {
            throw new RefusedException($"You can import up to {BankFile.MostRows} lines at a time.");
        }

        return ledgers.ChangeAsync(householdId, ledger => Record(ledger, householdId, accountId, rows, clock.Today()), cancellationToken);
    }

    /// <summary>Records the lines of a bank's file.</summary>
    /// <param name="ledger">The household's ledger.</param>
    /// <param name="householdId">Whose ledger it is.</param>
    /// <param name="accountId">The account the bank's file is for.</param>
    /// <param name="rows">What to record.</param>
    /// <param name="today">Today's date for the household.</param>
    /// <exception cref="RefusedException">A row breaks a rule.</exception>
    internal static void Record(Ledger ledger, Guid householdId, Guid accountId, IReadOnlyList<ImportRow> rows, DateOnly today)
    {
        var startedBills = new HashSet<Guid>();

        // Oldest first, because the bank may start with the newest, and bills move on from one date to the next.
        foreach (var row in rows.OrderBy(row => row.Date))
        {
            try
            {
                if (row.Bill is { } bill)
                {
                    // A file can pay a weekly bill several times. Only the first date was on the household's screen.
                    PayBill(ledger, EntryIdFor(householdId, row.Id), accountId, row, startedBills.Add(bill.Id) ? bill.Due : null, today);
                }
                else
                {
                    Record(ledger, EntryIdFor(householdId, row.Id), accountId, row, today);
                }
            }
            catch (RefusedException refused)
            {
                throw new RefusedException($"{row.Description} on {row.Date:d MMM}: {refused.Message}");
            }
        }
    }

    private static void PayBill(Ledger ledger, Guid entryId, Guid accountId, ImportRow row, DateOnly? due, DateOnly today)
    {
        var bill = ledger.Bills.SingleOrDefault(each => each.Id == row.Bill!.Id && Math.Sign(each.ChangeTo(accountId).Cents) == Math.Sign(row.Amount.Cents))
            ?? throw new RefusedException("That one was changed or stopped, or isn't for this line.");

        ledger.PayBill(entryId, bill.Id, due ?? bill.Due, SizeOf(row.Amount), row.Date, today);
    }

    private static Money SizeOf(Money amount) => new(Math.Abs(Math.Max(amount.Cents, -long.MaxValue)));

    private static void Record(Ledger ledger, Guid id, Guid accountId, ImportRow row, DateOnly today)
    {
        var isMoneyOut = row.Amount.IsNegative;
        var amount = SizeOf(row.Amount);

        switch (row)
        {
            case { OtherAccountId: { } other } when isMoneyOut:
                ledger.RecordTransfer(id, accountId, other, amount, row.Date, row.Description, today);
                break;
            case { OtherAccountId: { } other }:
                ledger.RecordTransfer(id, other, accountId, amount, row.Date, row.Description, today);
                break;
            case { EnvelopeId: { } envelope } when isMoneyOut:
                ledger.RecordSpending(id, accountId, envelope, amount, row.Date, row.Description, today);
                break;
            case { EnvelopeId: { } envelope }:
                ledger.RecordRefund(id, accountId, envelope, amount, row.Date, row.Description, today);
                break;
            case var _ when isMoneyOut:
                throw new RefusedException("Choose an envelope.");
            default:
                ledger.RecordIncome(id, accountId, amount, row.Date, row.Description, today);
                break;
        }
    }

    /// <summary>
    /// The same row always gets the same ID, so the ledger refuses it a second time. Mixing in the household means
    /// that nobody can choose the ID of another household's entry. The first bytes are the time, which entries sort by.
    /// </summary>
    /// <param name="householdId">Whose entry it is.</param>
    /// <param name="rowId">The ID it had in the preview.</param>
    private static Guid EntryIdFor(Guid householdId, Guid rowId)
    {
        const int TimeBytes = 6;
        var row = rowId.ToByteArray(bigEndian: true);
        var hash = SHA256.HashData([.. householdId.ToByteArray(), .. row]);

        return new Guid([.. row[..TimeBytes], .. hash[TimeBytes..row.Length]], bigEndian: true);
    }
}
