using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain;

/// <summary>
/// The household's whole budget, rebuilt from its events. Accounts say where money is; envelopes say what it is for.
/// The two always agree: money in accounts = money in envelopes + unassigned money (see docs/adr/0007).
/// </summary>
public sealed class Ledger
{
    public const int LongestName = 100;
    public const int LongestDescription = 200;
    public const int MonthsAhead = 12;
    public const int LongestGoalInYears = 30;

    /// <summary>The largest single amount. It keeps totals far from the point where cents stop fitting in a number.</summary>
    public static readonly Money LargestAmount = Money.FromDollars(1_000_000_000m);

    private readonly Dictionary<Guid, Account> _accounts = [];
    private readonly Dictionary<Guid, Envelope> _envelopes = [];
    private readonly Dictionary<Guid, Bill> _bills = [];
    private readonly List<Bill> _stoppedBills = [];
    private readonly Dictionary<Guid, Guid?> _splits = [];
    private readonly Dictionary<Guid, (Guid AccountId, bool IsStart)> _corrections = [];
    private readonly List<Posting> _postings = [];
    private readonly List<LedgerEvent> _newEvents = [];

    /// <summary>Whether it was filled with a made-up household's money, for looking around.</summary>
    public bool IsExample { get; private set; }

    /// <summary>What happened since the ledger was rebuilt, ready to be saved.</summary>
    public IReadOnlyList<LedgerEvent> NewEvents => _newEvents;

    public IEnumerable<Account> Accounts => _accounts.Values.OrderBy(account => account.Name, StringComparer.OrdinalIgnoreCase);

    public IEnumerable<Envelope> Envelopes => _envelopes.Values.OrderByDescending(envelope => envelope.IsPinned).ThenBy(envelope => envelope.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Bills that somebody stopped, as they were then.</summary>
    public IReadOnlyList<Bill> StoppedBills => _stoppedBills;

    /// <summary>The household's regular bills, with the one due next first.</summary>
    public IEnumerable<Bill> Bills => _bills.Values.OrderBy(bill => bill.Due).ThenBy(bill => bill.Name, StringComparer.OrdinalIgnoreCase);

    public static Ledger Replay(IEnumerable<LedgerEvent> history)
    {
        var ledger = new Ledger();

        foreach (var past in history)
        {
            ledger.Apply(past);
        }

        return ledger;
    }

    /// <summary>Whether a bill can still be paid, which a closed account on either side prevents.</summary>
    /// <param name="bill">One of the household's bills.</param>
    public bool HasOpenAccounts(Bill bill) =>
        !_accounts.Values.Any(account => account.IsClosed && (account.Id == bill.AccountId || account.Id == bill.ToAccountId));

    public Money AccountBalance(Guid accountId) => Total(_postings.Where(posting => posting.AccountId == accountId));

    /// <summary>What an envelope holds at the end of a month, with everything carried over from earlier months.</summary>
    /// <param name="envelopeId">The envelope to look at.</param>
    /// <param name="month">Any day in the month.</param>
    public Money EnvelopeBalance(Guid envelopeId, DateOnly month) =>
        Total(UpToEndOf(month).Where(posting => posting.EnvelopeId == envelopeId));

    /// <summary>What was assigned to an envelope in one month, less what was taken back or moved out.</summary>
    /// <param name="envelopeId">The envelope to look at.</param>
    /// <param name="month">Any day in the month.</param>
    public Money Assigned(Guid envelopeId, DateOnly month) =>
        Total(During(month).Where(posting => posting.EnvelopeId == envelopeId && posting.EntryId is null));

    /// <summary>What was spent from an envelope in one month, less refunds.</summary>
    /// <param name="envelopeId">The envelope to look at.</param>
    /// <param name="month">Any day in the month.</param>
    public Money Spent(Guid envelopeId, DateOnly month) =>
        Money.Zero - Total(During(month).Where(posting => posting.EnvelopeId == envelopeId && posting.EntryId is not null));

    /// <summary>Money in all accounts at the end of a month, less what is owed.</summary>
    /// <param name="month">Any day in the month.</param>
    public Money InAccounts(DateOnly month) => Total(UpToEndOf(month).Where(posting => posting.AccountId is not null));

    /// <summary>Money in accounts at the end of a month that is in no envelope.</summary>
    /// <param name="month">Any day in the month.</param>
    public Money Unassigned(DateOnly month) =>
        InAccounts(month) - Total(UpToEndOf(month).Where(posting => posting.EnvelopeId is not null));

    /// <summary>What can still be assigned in a month without using money that a later month already relies on.</summary>
    /// <param name="month">Any day in the month.</param>
    public Money CanAssign(DateOnly month) => LowestFrom(month, Unassigned);

    /// <summary>What can still leave an envelope in a month without using money that a later month already relies on.</summary>
    /// <param name="envelopeId">The envelope to look at.</param>
    /// <param name="month">Any day in the month.</param>
    public Money CanTakeFrom(Guid envelopeId, DateOnly month) =>
        LowestFrom(month, later => EnvelopeBalance(envelopeId, later));

    public void StartExample()
    {
        RefuseWhen(_accounts.Count > 0 || _envelopes.Count > 0, "Example money can only go into an empty budget.");

        Record(new ExampleStarted());
    }

    /// <summary>Empties a budget that started as an example, so that the household can start its own.</summary>
    public void ClearExample()
    {
        RefuseWhen(!IsExample, "Only example money can be cleared.");

        Record(new BudgetCleared());
    }

    public void OpenAccount(Guid id, string name, Money openingBalance, DateOnly openedOn, DateOnly today)
    {
        CheckBalance(openingBalance);
        RefuseWhen(openedOn > today, "The date can't be in the future.");

        Record(new AccountOpened(id, NewAccountName(id, name), openingBalance, openedOn));
    }

    public void RenameAccount(Guid id, string name)
    {
        var account = OpenAccountWith(id);

        Record(new AccountRenamed(account.Id, NewAccountName(id, name)));
    }

    public void CloseAccount(Guid id)
    {
        var account = OpenAccountWith(id);
        RefuseWhen(AccountBalance(id) != Money.Zero, $"{account.Name} can only be closed when its balance is $0.");

        Record(new AccountClosed(id));
    }

    public void ReopenAccount(Guid id)
    {
        RefuseWhen(!_accounts.TryGetValue(id, out var account) || !account.IsClosed, "That account doesn't exist or is open.");
        NewAccountName(id, account!.Name);

        Record(new AccountReopened(id));
    }

    public void CreateEnvelope(Guid id, string name) => Record(new EnvelopeCreated(id, NewEnvelopeName(id, name)));

    public void RenameEnvelope(Guid id, string name)
    {
        var envelope = ActiveEnvelopeWith(id);

        Record(new EnvelopeRenamed(envelope.Id, NewEnvelopeName(id, name)));
    }

    /// <summary>Sets what the household wants to put in an envelope every month, or to have in it by the end of some month.</summary>
    /// <param name="id">The envelope.</param>
    /// <param name="goal">The amount, or $0 for no goal.</param>
    /// <param name="by">Any day in the month to have it by the end of, or nothing to put it in every month.</param>
    /// <param name="today">Today's date for the household.</param>
    public void SetGoal(Guid id, Money goal, DateOnly? by, DateOnly today)
    {
        var envelope = ActiveEnvelopeWith(id);
        RefuseWhen(goal.IsNegative, "A goal can't be less than $0.");
        RefuseWhen(goal.Cents > LargestAmount.Cents, "That amount is too large.");

        var byMonth = by is { } day ? FirstDayOf(day) : (DateOnly?)null;
        RefuseWhen(byMonth < FirstDayOf(today), "A goal can't be for a month that has passed.");
        RefuseWhen(byMonth > today.AddYears(LongestGoalInYears), $"A goal can be up to {LongestGoalInYears} years ahead.");

        Record(new EnvelopeGoalSet(envelope.Id, goal, byMonth));
    }

    /// <summary>Puts an envelope in a group with others, such as "Home".</summary>
    /// <param name="id">The envelope.</param>
    /// <param name="group">The group's name, or blank to take the envelope out of its group.</param>
    public void GroupEnvelope(Guid id, string group)
    {
        var envelope = ActiveEnvelopeWith(id);
        var trimmed = group.Trim();
        CheckText("name", trimmed, LongestName);
        var otherGroups = Envelopes.Where(each => each.Id != id).Select(each => each.Group);
        var sameGroup = otherGroups.FirstOrDefault(each => each.Equals(trimmed, StringComparison.OrdinalIgnoreCase));

        Record(new EnvelopeGrouped(envelope.Id, sameGroup ?? trimmed));
    }

    public void NoteEnvelope(Guid id, string note)
    {
        var envelope = ActiveEnvelopeWith(id);
        var trimmed = note.Trim();
        CheckText("note", trimmed, LongestDescription);

        Record(new EnvelopeNoted(envelope.Id, trimmed));
    }

    public void PinEnvelope(Guid id, bool isPinned)
    {
        var envelope = ActiveEnvelopeWith(id);

        if (envelope.IsPinned != isPinned)
        {
            Record(new EnvelopePinned(envelope.Id, isPinned));
        }
    }

    public void ArchiveEnvelope(Guid id, DateOnly today)
    {
        var envelope = ActiveEnvelopeWith(id);
        RefuseWhen(
            MonthsFrom(today).Any(month => EnvelopeBalance(id, month) != Money.Zero),
            $"{envelope.Name} can only be archived when it holds $0.");

        Record(new EnvelopeArchived(id));
    }

    public void RestoreEnvelope(Guid id)
    {
        RefuseWhen(!_envelopes.TryGetValue(id, out var envelope) || !envelope.IsArchived, "That envelope doesn't exist or isn't archived.");
        NewEnvelopeName(id, envelope!.Name);

        Record(new EnvelopeRestored(id));
    }

    public void RecordIncome(Guid entryId, Guid accountId, Money amount, DateOnly date, string description, DateOnly today)
    {
        CheckEntry(entryId, amount, date, today, accountId);

        Record(new IncomeRecorded(entryId, accountId, amount, date, Description(description)));
    }

    /// <summary>Records money that left an account and an envelope.</summary>
    /// <param name="entryId">Identifies the entry.</param>
    /// <param name="accountId">The account it was paid from.</param>
    /// <param name="envelopeId">The envelope it was paid from.</param>
    /// <param name="amount">What it cost.</param>
    /// <param name="date">When the money moved.</param>
    /// <param name="description">What the household wrote about it.</param>
    /// <param name="today">Today's date for the household.</param>
    /// <param name="splitId">The same for every part of one purchase that is split between envelopes.</param>
    public void RecordSpending(Guid entryId, Guid accountId, Guid envelopeId, Money amount, DateOnly date, string description, DateOnly today, Guid? splitId = null)
    {
        CheckEntry(entryId, amount, date, today, accountId);
        ActiveEnvelopeWith(envelopeId);

        Record(new SpendingRecorded(entryId, accountId, envelopeId, amount, date, Description(description), splitId));
    }

    public void RecordRefund(Guid entryId, Guid accountId, Guid envelopeId, Money amount, DateOnly date, string description, DateOnly today)
    {
        CheckEntry(entryId, amount, date, today, accountId);
        ActiveEnvelopeWith(envelopeId);

        Record(new RefundRecorded(entryId, accountId, envelopeId, amount, date, Description(description)));
    }

    public void RecordTransfer(Guid entryId, Guid fromAccountId, Guid toAccountId, Money amount, DateOnly date, string description, DateOnly today)
    {
        RefuseWhen(fromAccountId == toAccountId, "Choose two different accounts.");
        CheckEntry(entryId, amount, date, today, fromAccountId, toAccountId);

        Record(new TransferRecorded(entryId, fromAccountId, toAccountId, amount, date, Description(description)));
    }

    /// <summary>Makes an account's balance match the bank's, by recording the difference today.</summary>
    /// <param name="entryId">Identifies the correction.</param>
    /// <param name="accountId">The account to correct.</param>
    /// <param name="actualBalance">What the bank says.</param>
    /// <param name="today">Today's date for the household.</param>
    public void CorrectBalance(Guid entryId, Guid accountId, Money actualBalance, DateOnly today)
    {
        var account = OpenAccountWith(accountId);
        CheckNewEntry(entryId);
        CheckBalance(actualBalance);
        var change = actualBalance - AccountBalance(accountId);
        RefuseWhen(change == Money.Zero, $"{account.Name} already has that balance.");

        Record(new BalanceCorrected(entryId, accountId, change, today));
    }

    /// <summary>Whether somebody has said what was in an account before its first entry, and didn't undo it.</summary>
    /// <param name="accountId">The account to look at.</param>
    public bool IsStarted(Guid accountId) => _corrections.ContainsValue((accountId, IsStart: true));

    /// <summary>The day of every entry in an account, except corrections, in no particular order.</summary>
    /// <param name="accountId">The account to look at.</param>
    public IEnumerable<DateOnly> EntryDays(Guid accountId) =>
        _postings
            .Where(posting => posting.AccountId == accountId && posting.EntryId is { } entryId && !_corrections.ContainsKey(entryId))
            .Select(posting => posting.Date);

    /// <summary>The day of the newest entry or correction in an account, or the day it was opened when there is none.</summary>
    /// <param name="accountId">The account to look at.</param>
    public DateOnly LastDay(Guid accountId) => _postings.Where(posting => posting.AccountId == accountId).Max(posting => posting.Date);

    /// <summary>
    /// Starts a budget from an account whose entries came from the bank without a balance. What was there before them is
    /// worked out from what the bank says is there after them. Then each month's spending is covered, as far as the money goes.
    /// </summary>
    /// <param name="entryId">Identifies the correction for what was there before.</param>
    /// <param name="accountId">The account.</param>
    /// <param name="balance">What the bank says is there at the end of the last day.</param>
    /// <param name="lastDay">The last day that somebody saw when they gave the balance.</param>
    /// <param name="today">Today's date for the household.</param>
    public void StartFrom(Guid entryId, Guid accountId, Money balance, DateOnly lastDay, DateOnly today)
    {
        var account = OpenAccountWith(accountId);
        CheckNewEntry(entryId);
        CheckBalance(balance);
        RefuseWhen(IsStarted(accountId), $"{account.Name} already has its balance.");
        RefuseWhen(!EntryDays(accountId).Any(), $"{account.Name} has no entries yet.");
        RefuseWhen(LastDay(accountId) != lastDay, $"{account.Name} has changed since. Check which day the balance is for.");
        var firstDay = EntryDays(accountId).Min();

        // They only made up for what was missing, which this now replaces.
        foreach (var correction in _corrections.Where(each => each.Value.AccountId == accountId).Select(each => each.Key).ToList())
        {
            UndoEntry(correction);
        }

        // Also when it is $0, because it shows that somebody gave the balance.
        Record(new BalanceCorrected(entryId, accountId, balance - AccountBalance(accountId), firstDay.AddDays(-1)));

        foreach (var month in MonthsFrom(firstDay).Where(month => month <= today).Order().ToList())
        {
            CoverWhatItCan(month, today);
        }
    }

    /// <summary>The split purchase that an entry is or was part of, if any.</summary>
    /// <param name="entryId">The entry, which may be undone.</param>
    public Guid? SplitOf(Guid entryId) => _splits.GetValueOrDefault(entryId);

    /// <summary>Takes back an income, spending, refund, transfer or correction that was a mistake.</summary>
    /// <param name="entryId">The entry to take back.</param>
    public void UndoEntry(Guid entryId)
    {
        var postings = _postings.Where(posting => posting.EntryId == entryId).ToList();
        RefuseWhen(postings.Count == 0, "That entry doesn't exist or was already undone.");

        // Undoing changes balances, and closed accounts and archived envelopes must stay at $0.
        RefuseWhen(
            postings.Exists(posting => posting.AccountId is { } accountId ? _accounts[accountId].IsClosed : _envelopes[posting.EnvelopeId!.Value].IsArchived),
            "That entry can't change any more, because its account is closed or its envelope is archived.");

        Record(new EntryUndone(entryId));
    }

    public void Assign(Guid envelopeId, DateOnly month, Money amount, DateOnly today)
    {
        ActiveEnvelopeWith(envelopeId);
        CheckBudgeting(month, amount, today);
        RefuseWhen(amount.Cents > CanAssign(month).Cents, "You don't have that much unassigned money.");

        Record(new MoneyAssigned(envelopeId, FirstDayOf(month), amount));
    }

    /// <summary>Puts money in several envelopes, or in none when one of them is refused.</summary>
    /// <param name="amounts">How much to put in each.</param>
    /// <param name="month">Any day in the month.</param>
    /// <param name="today">Today's date for the household.</param>
    public void AssignMany(IReadOnlyList<(Guid EnvelopeId, Money Amount)> amounts, DateOnly month, DateOnly today)
    {
        RefuseWhen(amounts.DistinctBy(each => each.EnvelopeId).Count() < amounts.Count, "Give each envelope one amount.");

        AssignEach(amounts, month, today);
    }

    /// <summary>What each envelope got last month, for those that haven't got anything yet this month.</summary>
    /// <param name="month">Any day in this month.</param>
    public IReadOnlyList<(Guid EnvelopeId, Money Amount)> SameAsLastMonth(DateOnly month) =>
        Envelopes
            .Where(envelope => !envelope.IsArchived && Assigned(envelope.Id, month) == Money.Zero)
            .Select(envelope => (envelope.Id, Amount: Assigned(envelope.Id, FirstDayOf(month).AddMonths(-1))))
            .Where(last => last.Amount.Cents > 0)
            .ToList();

    public void AssignSameAsLastMonth(DateOnly month, DateOnly today)
    {
        var amounts = SameAsLastMonth(month);
        RefuseWhen(amounts.Count == 0, "Last month has nothing left to copy.");

        AssignEach(amounts, month, today);
    }

    /// <summary>What each envelope still needs this month to reach its goal, for those that need anything.</summary>
    /// <param name="month">Any day in the month.</param>
    public IReadOnlyList<(Guid EnvelopeId, Money Amount)> NeededForGoals(DateOnly month) =>
        Envelopes
            .Where(envelope => !envelope.IsArchived && envelope.Goal != Money.Zero)
            .Select(envelope => (envelope.Id, Amount: NeededForGoal(envelope, month)))
            .Where(needed => needed.Amount.Cents > 0)
            .ToList();

    private Money NeededForGoal(Envelope envelope, DateOnly month)
    {
        var assigned = Assigned(envelope.Id, month);

        if (envelope.GoalBy is not { } by)
        {
            return envelope.Goal - assigned;
        }

        var monthsLeft = ((by.Year - month.Year) * 12) + by.Month - month.Month + 1;
        var missing = envelope.Goal - EnvelopeBalance(envelope.Id, FirstDayOf(month).AddMonths(-1));

        // Once that month has passed, or it has enough, there is nothing to ask for.
        if (monthsLeft < 1 || missing.Cents <= assigned.Cents)
        {
            return Money.Zero;
        }

        // An equal share for every month that is left, rounded up so that the last month never needs more.
        // More than enough at the start isn't shared, because all of it makes up for money taken out this month.
        return new Money(Math.Min(missing.Cents, (missing.Cents + monthsLeft - 1) / monthsLeft)) - assigned;
    }

    public void AssignToGoals(DateOnly month, DateOnly today)
    {
        var amounts = NeededForGoals(month);
        RefuseWhen(amounts.Count == 0, "No goal needs more money this month.");

        AssignEach(amounts, month, today);
    }

    /// <summary>Puts enough in every overspent envelope to bring it back to $0.</summary>
    /// <param name="month">Any day in the month.</param>
    /// <param name="today">Today's date for the household.</param>
    public void CoverOverspending(DateOnly month, DateOnly today)
    {
        var amounts = Envelopes
            .Select(envelope => (envelope.Id, Amount: Money.Zero - EnvelopeBalance(envelope.Id, month)))
            .Where(overspent => overspent.Amount.Cents > 0)
            .ToList();
        RefuseWhen(amounts.Count == 0, "Nothing is overspent.");

        AssignEach(amounts, month, today);
    }

    /// <summary>Puts money in overspent envelopes until they are back at $0 or the money runs out, as it does for a card that owes.</summary>
    /// <param name="month">The first day of the month.</param>
    /// <param name="today">Today's date for the household.</param>
    private void CoverWhatItCan(DateOnly month, DateOnly today)
    {
        var ready = CanAssign(month);

        foreach (var envelope in Envelopes.Where(envelope => !envelope.IsArchived).ToList())
        {
            // Money that somebody put in since then may have covered it already.
            var assignedSince = Total(UpToEndOf(today).Where(posting => posting.EnvelopeId == envelope.Id && posting.EntryId is null && FirstDayOf(posting.Date) > month));
            var overspent = Money.Zero - EnvelopeBalance(envelope.Id, month) - assignedSince;
            var amount = new Money(Math.Min(overspent.Cents, ready.Cents));

            if (amount.Cents > 0)
            {
                Record(new MoneyAssigned(envelope.Id, FirstDayOf(month), amount));
                ready -= amount;
            }
        }
    }

    public void TakeBack(Guid envelopeId, DateOnly month, Money amount, DateOnly today)
    {
        CheckBudgeting(month, amount, today);
        CheckEnvelopeHolds(envelopeId, month, amount);

        Record(new MoneyTakenBack(envelopeId, FirstDayOf(month), amount));
    }

    public void Move(Guid fromEnvelopeId, Guid toEnvelopeId, DateOnly month, Money amount, DateOnly today)
    {
        RefuseWhen(fromEnvelopeId == toEnvelopeId, "Choose two different envelopes.");
        CheckBudgeting(month, amount, today);
        CheckEnvelopeHolds(fromEnvelopeId, month, amount);
        ActiveEnvelopeWith(toEnvelopeId);

        Record(new MoneyMoved(fromEnvelopeId, toEnvelopeId, FirstDayOf(month), amount));
    }

    public void AddBill(Bill bill, DateOnly today)
    {
        CheckDueSoon(bill.FirstDue, today);
        var name = CheckBill(bill);

        Record(new BillAdded(bill.Id, name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, bill.ToAccountId));
    }

    /// <summary>Changes a bill from its next date on. Its earlier payments stay as they are.</summary>
    /// <param name="bill">What the bill should be, first due on its next date.</param>
    /// <param name="due">The date that was due, so that somebody who just paid it isn't asked to pay it again.</param>
    /// <param name="today">Today's date for the household.</param>
    public void ChangeBill(Bill bill, DateOnly due, DateOnly today)
    {
        BillDue(bill.Id, due);

        if (bill.FirstDue != due)
        {
            CheckDueSoon(bill.FirstDue, today);
        }

        var name = CheckBill(bill);

        Record(new BillChanged(bill.Id, name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, bill.ToAccountId));
    }

    /// <summary>Records the spending for a bill, or the income or transfer that it is instead, and moves the bill on to its next date. The next one is expected to be the same.</summary>
    /// <param name="entryId">Identifies the new entry.</param>
    /// <param name="id">The bill.</param>
    /// <param name="due">The date that was due, so that two people can't pay the same one twice.</param>
    /// <param name="amount">How much it was this time.</param>
    /// <param name="paidOn">When it was paid.</param>
    /// <param name="today">Today's date for the household.</param>
    public void PayBill(Guid entryId, Guid id, DateOnly due, Money amount, DateOnly paidOn, DateOnly today)
    {
        var bill = BillDue(id, due);
        CheckNotTooEarly(due, today);

        if (bill.EnvelopeId is { } envelopeId)
        {
            RecordSpending(entryId, bill.AccountId, envelopeId, amount, paidOn, bill.Name, today);
        }
        else if (bill.ToAccountId is { } toAccountId)
        {
            RecordTransfer(entryId, bill.AccountId, toAccountId, amount, paidOn, bill.Name, today);
        }
        else
        {
            RecordIncome(entryId, bill.AccountId, amount, paidOn, bill.Name, today);
        }

        Record(new BillPaid(id, entryId, amount));
    }

    public void SkipBill(Guid id, DateOnly due, DateOnly today)
    {
        BillDue(id, due);
        CheckNotTooEarly(due, today);

        Record(new BillSkipped(id));
    }

    public void StopBill(Guid id)
    {
        RefuseWhen(!_bills.ContainsKey(id), "That one was already stopped.");

        Record(new BillStopped(id));
    }

    private static DateOnly FirstDayOf(DateOnly date) => new(date.Year, date.Month, 1);

    private static Money Total(IEnumerable<Posting> postings) =>
        postings.Aggregate(Money.Zero, (total, posting) => total + posting.Amount);

    private static void RefuseWhen(bool broken, string reason)
    {
        if (broken)
        {
            throw new RefusedException(reason);
        }
    }

    private static void CheckAmount(Money amount)
    {
        RefuseWhen(amount.Cents <= 0, "The amount must be more than $0.");
        RefuseWhen(amount.Cents > LargestAmount.Cents, "That amount is too large.");
    }

    private static void CheckBalance(Money balance) =>
        RefuseWhen(balance.Cents > LargestAmount.Cents || balance.Cents < -LargestAmount.Cents, "That amount is too large.");

    private static void CheckDueSoon(DateOnly due, DateOnly today) =>
        RefuseWhen(due < today.AddYears(-1) || due > today.AddYears(1), "The date must be within a year from today.");

    private static void CheckNotTooEarly(DateOnly due, DateOnly today) =>
        RefuseWhen(due > today.AddYears(1), "That one isn't due for more than a year.");

    private static void CheckText(string what, string text, int longest)
    {
        RefuseWhen(text.Length > longest, $"The {what} can't be longer than {longest} characters.");
        RefuseWhen(text.Any(char.IsControl), $"The {what} can't contain line breaks or control characters.");
    }

    private static string Description(string description)
    {
        var trimmed = description.Trim();
        CheckText("description", trimmed, LongestDescription);

        return trimmed;
    }

    private static string NewName(string name, IEnumerable<string> takenNames)
    {
        var trimmed = name.Trim();
        RefuseWhen(trimmed.Length == 0, "The name can't be blank.");
        CheckText("name", trimmed, LongestName);
        RefuseWhen(takenNames.Contains(trimmed, StringComparer.OrdinalIgnoreCase), $"There is already one called {trimmed}.");

        return trimmed;
    }

    private static void CheckBudgeting(DateOnly month, Money amount, DateOnly today)
    {
        CheckAmount(amount);
        RefuseWhen(FirstDayOf(month) > FirstDayOf(today).AddMonths(MonthsAhead), $"You can budget up to {MonthsAhead} months ahead.");
    }

    private string NewAccountName(Guid id, string name) =>
        NewName(name, _accounts.Values.Where(account => account.Id != id && !account.IsClosed).Select(account => account.Name));

    private string NewEnvelopeName(Guid id, string name) =>
        NewName(name, _envelopes.Values.Where(envelope => envelope.Id != id && !envelope.IsArchived).Select(envelope => envelope.Name));

    private Account OpenAccountWith(Guid id) =>
        _accounts.TryGetValue(id, out var account) && !account.IsClosed
            ? account
            : throw new RefusedException("That account doesn't exist or is closed.");

    private Envelope ActiveEnvelopeWith(Guid id) =>
        _envelopes.TryGetValue(id, out var envelope) && !envelope.IsArchived
            ? envelope
            : throw new RefusedException("That envelope doesn't exist or is archived.");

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
        OpenAccountWith(bill.AccountId);

        if (bill.EnvelopeId is { } envelopeId)
        {
            ActiveEnvelopeWith(envelopeId);
            RefuseWhen(bill.ToAccountId is not null, "A transfer between your accounts doesn't use an envelope.");
        }

        if (bill.ToAccountId is { } toAccountId)
        {
            OpenAccountWith(toAccountId);
            RefuseWhen(toAccountId == bill.AccountId, "Choose two different accounts.");
        }

        RefuseWhen(!Enum.IsDefined(bill.Every), "Choose how often the bill comes.");

        return NewName(bill.Name, _bills.Values.Where(other => other.Id != bill.Id).Select(other => other.Name));
    }

    private void AssignEach(IEnumerable<(Guid EnvelopeId, Money Amount)> amounts, DateOnly month, DateOnly today)
    {
        foreach (var (envelopeId, amount) in amounts)
        {
            Assign(envelopeId, month, amount, today);
        }
    }

    private void CheckEntry(Guid entryId, Money amount, DateOnly date, DateOnly today, params ReadOnlySpan<Guid> accountIds)
    {
        CheckNewEntry(entryId);
        CheckAmount(amount);
        RefuseWhen(date > today, "The date can't be in the future.");

        foreach (var accountId in accountIds)
        {
            var account = OpenAccountWith(accountId);
            // The opening balance already includes everything before it.
            RefuseWhen(date < account.OpenedOn, $"The date can't be before {account.Name} was opened.");
        }
    }

    private void CheckNewEntry(Guid entryId) =>
        RefuseWhen(_postings.Any(posting => posting.EntryId == entryId), "That was already saved.");

    private void CheckEnvelopeHolds(Guid envelopeId, DateOnly month, Money amount)
    {
        var envelope = ActiveEnvelopeWith(envelopeId);
        RefuseWhen(amount.Cents > CanTakeFrom(envelopeId, month).Cents, $"{envelope.Name} doesn't hold that much.");
    }

    private IEnumerable<Posting> UpToEndOf(DateOnly month) =>
        _postings.Where(posting => FirstDayOf(posting.Date) <= FirstDayOf(month));

    private IEnumerable<Posting> During(DateOnly month) =>
        _postings.Where(posting => FirstDayOf(posting.Date) == FirstDayOf(month));

    private Money LowestFrom(DateOnly month, Func<DateOnly, Money> balanceAt) =>
        // shortcut: adds everything up again for each month, fine for one household; keep running totals if it gets slow.
        new(MonthsFrom(month).Min(each => balanceAt(each).Cents));

    private IEnumerable<DateOnly> MonthsFrom(DateOnly month) =>
        // Balances only change in months with postings, so the others don't need checking.
        _postings
            .Select(posting => FirstDayOf(posting.Date))
            .Append(FirstDayOf(month))
            .Where(each => each >= FirstDayOf(month))
            .Distinct();

    private void Record(LedgerEvent happened)
    {
        Apply(happened);
        _newEvents.Add(happened);
    }

    private void Apply(LedgerEvent happened)
    {
        switch (happened)
        {
            case ExampleStarted:
                IsExample = true;
                break;
            case BudgetCleared:
                IsExample = false;
                _accounts.Clear();
                _envelopes.Clear();
                _bills.Clear();
                _stoppedBills.Clear();
                _postings.Clear();
                _corrections.Clear();
                break;
            case AccountOpened e:
                _accounts.Add(e.AccountId, new Account(e.AccountId, e.Name, e.OpenedOn));
                PostToAccount(null, e.AccountId, e.OpenedOn, e.OpeningBalance);
                break;
            case AccountRenamed e:
                _accounts[e.AccountId] = _accounts[e.AccountId] with { Name = e.Name };
                break;
            case AccountClosed e:
                _accounts[e.AccountId] = _accounts[e.AccountId] with { IsClosed = true };
                break;
            case AccountReopened e:
                _accounts[e.AccountId] = _accounts[e.AccountId] with { IsClosed = false };
                break;
            case IncomeRecorded e:
                PostToAccount(e.EntryId, e.AccountId, e.Date, e.Amount);
                break;
            case SpendingRecorded e:
                PostToAccount(e.EntryId, e.AccountId, e.Date, Money.Zero - e.Amount);
                PostToEnvelope(e.EntryId, e.EnvelopeId, e.Date, Money.Zero - e.Amount);
                _splits[e.EntryId] = e.SplitId;
                break;
            case RefundRecorded e:
                PostToAccount(e.EntryId, e.AccountId, e.Date, e.Amount);
                PostToEnvelope(e.EntryId, e.EnvelopeId, e.Date, e.Amount);
                break;
            case TransferRecorded e:
                PostToAccount(e.EntryId, e.FromAccountId, e.Date, Money.Zero - e.Amount);
                PostToAccount(e.EntryId, e.ToAccountId, e.Date, e.Amount);
                break;
            case BalanceCorrected e:
                _corrections[e.EntryId] = (e.AccountId, EntryDays(e.AccountId).Any() && EntryDays(e.AccountId).Min() > e.Date);
                PostToAccount(e.EntryId, e.AccountId, e.Date, e.Change);
                break;
            case EntryUndone e:
                _postings.RemoveAll(posting => posting.EntryId == e.EntryId);
                _corrections.Remove(e.EntryId);
                break;
            default:
                ApplyToEnvelopes(happened);
                break;
        }
    }

    private void ApplyToEnvelopes(LedgerEvent happened)
    {
        switch (happened)
        {
            case EnvelopeCreated e:
                _envelopes.Add(e.EnvelopeId, new Envelope(e.EnvelopeId, e.Name));
                break;
            case EnvelopeRenamed e:
                _envelopes[e.EnvelopeId] = _envelopes[e.EnvelopeId] with { Name = e.Name };
                break;
            case EnvelopeGoalSet e:
                _envelopes[e.EnvelopeId] = _envelopes[e.EnvelopeId] with { Goal = e.Goal, GoalBy = e.GoalBy };
                break;
            case EnvelopeNoted e:
                _envelopes[e.EnvelopeId] = _envelopes[e.EnvelopeId] with { Note = e.Note };
                break;
            case EnvelopePinned e:
                _envelopes[e.EnvelopeId] = _envelopes[e.EnvelopeId] with { IsPinned = e.IsPinned };
                break;
            case EnvelopeGrouped e:
                _envelopes[e.EnvelopeId] = _envelopes[e.EnvelopeId] with { Group = e.Group };
                break;
            case EnvelopeArchived e:
                _envelopes[e.EnvelopeId] = _envelopes[e.EnvelopeId] with { IsArchived = true };
                break;
            case EnvelopeRestored e:
                _envelopes[e.EnvelopeId] = _envelopes[e.EnvelopeId] with { IsArchived = false };
                break;
            case MoneyAssigned e:
                PostToEnvelope(null, e.EnvelopeId, e.Month, e.Amount);
                break;
            case MoneyTakenBack e:
                PostToEnvelope(null, e.EnvelopeId, e.Month, Money.Zero - e.Amount);
                break;
            case MoneyMoved e:
                PostToEnvelope(null, e.FromEnvelopeId, e.Month, Money.Zero - e.Amount);
                PostToEnvelope(null, e.ToEnvelopeId, e.Month, e.Amount);
                break;
            default:
                ApplyToBills(happened);
                break;
        }
    }

    private void ApplyToBills(LedgerEvent happened)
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
                _stoppedBills.Add(_bills[e.BillId]);
                _bills.Remove(e.BillId);
                break;
            default:
                throw new NotSupportedException($"Unknown event {happened.GetType().Name}.");
        }
    }

    private void PostToAccount(Guid? entryId, Guid accountId, DateOnly date, Money amount) =>
        _postings.Add(new Posting(entryId, accountId, null, date, amount));

    private void PostToEnvelope(Guid? entryId, Guid envelopeId, DateOnly date, Money amount) =>
        _postings.Add(new Posting(entryId, null, envelopeId, date, amount));
}
