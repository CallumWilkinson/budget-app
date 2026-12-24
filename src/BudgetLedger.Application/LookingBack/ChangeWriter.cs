using System.Globalization;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.LookingBack;

/// <summary>
/// Puts events into plain English. It has to be given all of them in order, because later ones only have the IDs
/// of the accounts, envelopes, bills and entries that earlier ones named.
/// </summary>
internal sealed class ChangeWriter
{
    private readonly Dictionary<Guid, string> _names = [];

    public string Write(LedgerEvent happened) => happened switch
    {
        AccountOpened e => $"Opened {Named(e.AccountId, e.Name)} with {Dollars(e.OpeningBalance)}",
        AccountRenamed e => $"Renamed {_names[e.AccountId]} to {Named(e.AccountId, e.Name)}",
        AccountClosed e => $"Closed {_names[e.AccountId]}",
        AccountReopened e => $"Reopened {_names[e.AccountId]}",
        BalanceCorrected e => Named(e.EntryId, $"Corrected {_names[e.AccountId]} by {Dollars(e.Change)} to match the bank"),
        IncomeRecorded e => Named(e.EntryId, $"Income of {Dollars(e.Amount)} into {_names[e.AccountId]}{Details(e.Date, e.Description)}"),
        SpendingRecorded e => Named(e.EntryId, $"Spent {Dollars(e.Amount)} from {_names[e.EnvelopeId]}{Details(e.Date, e.Description)}"),
        RefundRecorded e => Named(e.EntryId, $"Refund of {Dollars(e.Amount)} to {_names[e.EnvelopeId]}{Details(e.Date, e.Description)}"),
        TransferRecorded e => Named(e.EntryId, $"Transferred {Dollars(e.Amount)} from {_names[e.FromAccountId]} to {_names[e.ToAccountId]}{Details(e.Date, e.Description)}"),
        EntryUndone e => $"Undone: {_names[e.EntryId]}",
        ExampleStarted => "Filled the budget with example money",
        BudgetCleared => "Cleared the example money",
        _ => WriteBudgeting(happened),
    };

    private string WriteBudgeting(LedgerEvent happened) => happened switch
    {
        EnvelopeCreated e => $"Created the envelope {Named(e.EnvelopeId, e.Name)}",
        EnvelopeRenamed e => $"Renamed {_names[e.EnvelopeId]} to {Named(e.EnvelopeId, e.Name)}",
        EnvelopeArchived e => $"Archived {_names[e.EnvelopeId]}",
        EnvelopeRestored e => $"Brought back {_names[e.EnvelopeId]}",
        EnvelopeNoted { Note: "" } e => $"Removed the note on {_names[e.EnvelopeId]}",
        EnvelopeNoted e => $"Wrote a note on {_names[e.EnvelopeId]}: {e.Note}",
        EnvelopePinned { IsPinned: true } e => $"Pinned {_names[e.EnvelopeId]} to the top",
        EnvelopePinned e => $"Unpinned {_names[e.EnvelopeId]}",
        EnvelopeGrouped { Group: "" } e => $"Took {_names[e.EnvelopeId]} out of its group",
        EnvelopeGrouped e => $"Put {_names[e.EnvelopeId]} in the group {e.Group}",
        EnvelopeGoalSet { Goal.Cents: 0 } e => $"Removed the goal of {_names[e.EnvelopeId]}",
        EnvelopeGoalSet { GoalBy: { } month } e => $"Set a goal for {_names[e.EnvelopeId]}: {Dollars(e.Goal)} by the end of {Month(month)}",
        EnvelopeGoalSet e => $"Set a goal for {_names[e.EnvelopeId]}: {Dollars(e.Goal)} every month",
        MoneyAssigned e => $"Put {Dollars(e.Amount)} in {_names[e.EnvelopeId]} for {Month(e.Month)}",
        MoneyTakenBack e => $"Took {Dollars(e.Amount)} out of {_names[e.EnvelopeId]} for {Month(e.Month)}",
        MoneyMoved e => $"Moved {Dollars(e.Amount)} from {_names[e.FromEnvelopeId]} to {_names[e.ToEnvelopeId]} for {Month(e.Month)}",
        BillAdded e => $"Added the {Named(e.BillId, Regular(e.Name, e.EnvelopeId, e.ToAccountId))} of {Dollars(e.Amount)}",
        BillChanged e => $"Changed the {_names[e.BillId]}: now the {Named(e.BillId, Regular(e.Name, e.EnvelopeId, e.ToAccountId))} of {Dollars(e.Amount)}",
        BillPaid e => $"Recorded the {_names[e.BillId]}",
        BillSkipped e => $"Skipped the {_names[e.BillId]} once",
        BillStopped e => $"Stopped the {_names[e.BillId]}",
        _ => throw new NotSupportedException($"Nobody wrote what {happened.GetType().Name} means."),
    };

    private string Named(Guid id, string name) => _names[id] = name;

    private static string Regular(string name, Guid? envelopeId, Guid? toAccountId) => (envelopeId, toAccountId) switch
    {
        (not null, _) => $"bill {name}",
        (_, not null) => $"regular transfer {name}",
        _ => $"regular income {name}",
    };

    private static string Dollars(Money money) => (money.Cents / 100m).ToString("$#,0.00;-$#,0.00", CultureInfo.InvariantCulture);

    private static string Month(DateOnly month) => month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    private static string Details(DateOnly date, string description)
    {
        var day = date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

        return description.Length == 0 ? $" on {day}" : $" on {day} ({description})";
    }
}
