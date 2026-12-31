using BudgetLedger.Domain.Events;
using static BudgetLedger.Domain.Rules;

namespace BudgetLedger.Domain;

/// <summary>
/// The bills in a ledger. It checks a change and says what happened; the ledger records that.
/// </summary>
/// <param name="checkAccount">Refuses an account that doesn't exist or is closed.</param>
/// <param name="checkEnvelope">Refuses an envelope that doesn't exist or is archived.</param>
internal sealed class BillList(Action<Guid> checkAccount, Action<Guid> checkEnvelope)
{
    private readonly Dictionary<Guid, Bill> _bills = [];
    private readonly List<Bill> _stopped = [];

    /// <summary>Bills that somebody stopped, as they were then.</summary>
    public IReadOnlyList<Bill> Stopped => _stopped;

    /// <summary>The regular bills, with the one due next first.</summary>
    public IEnumerable<Bill> All => _bills.Values.OrderBy(bill => bill.Due).ThenBy(bill => bill.Name, StringComparer.OrdinalIgnoreCase);

    public BillAdded Add(Bill bill, DateOnly today)
    {
        CheckDueSoon(bill.FirstDue, today);
        var name = CheckBill(bill);

        return new BillAdded(bill.Id, name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, bill.ToAccountId);
    }

    public BillChanged Change(Bill bill, DateOnly due, DateOnly today)
    {
        BillDue(bill.Id, due);

        if (bill.FirstDue != due)
        {
            CheckDueSoon(bill.FirstDue, today);
        }

        var name = CheckBill(bill);

        return new BillChanged(bill.Id, name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, bill.ToAccountId);
    }

    /// <summary>Finds a bill that can be paid or skipped now.</summary>
    /// <param name="id">The bill.</param>
    /// <param name="due">The date that was due, so that two people can't settle the same one twice.</param>
    /// <param name="today">Today's date for the household.</param>
    public Bill ToSettle(Guid id, DateOnly due, DateOnly today)
    {
        var bill = BillDue(id, due);
        CheckNotTooEarly(due, today);

        return bill;
    }

    public BillStopped Stop(Guid id)
    {
        RefuseWhen(!_bills.ContainsKey(id), "That one was already stopped.");

        return new BillStopped(id);
    }

    public void Clear()
    {
        _bills.Clear();
        _stopped.Clear();
    }

    public void Apply(LedgerEvent happened)
    {
        switch (happened)
        {
            case BillAdded e:
                _bills.Add(e.BillId, new Bill(e.BillId, e.Name, e.AccountId, e.EnvelopeId, e.Amount, e.FirstDue, e.Every, ToAccountId: e.ToAccountId));
                break;
            case BillChanged e:
                var before = _bills[e.BillId];
                var after = new Bill(e.BillId, e.Name, e.AccountId, e.EnvelopeId, e.Amount, e.FirstDue, e.Every, ToAccountId: e.ToAccountId);
                // With the same dates it keeps counting from the first one, so that a bill for the 31st stays one after February.
                _bills[e.BillId] = before.Due == after.Due && before.Every == after.Every
                    ? after with { FirstDue = before.FirstDue, Settled = before.Settled }
                    : after;
                break;
            case BillPaid e:
                _bills[e.BillId] = _bills[e.BillId] with { Amount = e.Amount, Settled = _bills[e.BillId].Settled + 1 };
                break;
            case BillSkipped e:
                _bills[e.BillId] = _bills[e.BillId] with { Settled = _bills[e.BillId].Settled + 1 };
                break;
            case BillStopped e:
                _stopped.Add(_bills[e.BillId]);
                _bills.Remove(e.BillId);
                break;
            default:
                throw new NotSupportedException($"Unknown event {happened.GetType().Name}.");
        }
    }

    private Bill BillDue(Guid id, DateOnly due)
    {
        var bill = _bills.GetValueOrDefault(id) ?? throw new RefusedException("That one was already stopped.");
        RefuseWhen(bill.Due != due, "That one was already recorded, skipped or changed.");

        return bill;
    }

    /// <summary>Refuses a bill that can't be kept, and tidies its name.</summary>
    /// <param name="bill">The new or changed bill.</param>
    private string CheckBill(Bill bill)
    {
        CheckAmount(bill.Amount);
        checkAccount(bill.AccountId);

        if (bill.EnvelopeId is { } envelopeId)
        {
            checkEnvelope(envelopeId);
            RefuseWhen(bill.ToAccountId is not null, "A transfer between your accounts doesn't use an envelope.");
        }

        if (bill.ToAccountId is { } toAccountId)
        {
            checkAccount(toAccountId);
            RefuseWhen(toAccountId == bill.AccountId, "Choose two different accounts.");
        }

        RefuseWhen(!Enum.IsDefined(bill.Every), "Choose how often the bill comes.");

        return NewName(bill.Name, _bills.Values.Where(other => other.Id != bill.Id).Select(other => other.Name));
    }

    private static void CheckDueSoon(DateOnly due, DateOnly today) =>
        RefuseWhen(due < today.AddYears(-1) || due > today.AddYears(1), "The date must be within a year from today.");

    private static void CheckNotTooEarly(DateOnly due, DateOnly today) =>
        RefuseWhen(due > today.AddYears(1), "That one isn't due for more than a year.");
}
