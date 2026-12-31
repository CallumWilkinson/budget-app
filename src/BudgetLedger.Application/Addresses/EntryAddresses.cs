using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Application.Addresses;

internal sealed class EntryAddresses(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock)
{
    private readonly EntryCommands _commands = new(ledgers, clock);
    private readonly ListEntries _list = new(entries, ledgers);
    private readonly FindEntries _find = new(new ListEntries(entries, ledgers));
    private readonly ExportEntries _export = new(new ListEntries(entries, ledgers));

    public IEnumerable<Address> All =>
    [
        Address.Get("entries/{month}", asked =>
            Reply.With(_list.ExecuteAsync(asked.HouseholdId, asked.Month(), asked.Month().AddMonths(1).AddDays(-1), asked.Cancellation))),

        Address.Get("entries/find", asked =>
            Reply.With(_find.ExecuteAsync(asked.HouseholdId, asked.Query("text"), asked.Cancellation))),

        Address.Get("entries/export", asked =>
            Reply.WithFile("text/csv", "budget.csv", ExportAsync(asked))),

        Address.Post<NewIncome>("entries/income", (asked, entry) =>
            Reply.WithId(_commands.RecordIncomeAsync(asked.HouseholdId, entry.AccountId, entry.Amount, entry.Date, entry.Description, entry.Replaces, asked.Cancellation))),

        Address.Post<NewSpending>("entries/spending", (asked, entry) =>
            Reply.WithId(_commands.RecordSpendingAsync(asked.HouseholdId, entry.AccountId, entry.EnvelopeId, entry.Amount, entry.Date, entry.Description, entry.Replaces, asked.Cancellation))),

        Address.Post<SplitPurchase>("entries/split", (asked, purchase) =>
            Reply.WithNothing(_commands.SplitSpendingAsync(asked.HouseholdId, purchase.AccountId, purchase.Date, purchase.Description, [.. purchase.Parts.OfType<SplitPart>()], asked.Cancellation))),

        Address.Post<NewSpending>("entries/refund", (asked, entry) =>
            Reply.WithId(_commands.RecordRefundAsync(asked.HouseholdId, entry.AccountId, entry.EnvelopeId, entry.Amount, entry.Date, entry.Description, entry.Replaces, asked.Cancellation))),

        Address.Post<NewTransfer>("entries/transfer", (asked, entry) =>
            Reply.WithId(_commands.RecordTransferAsync(asked.HouseholdId, entry.FromAccountId, entry.ToAccountId, entry.Amount, entry.Date, entry.Description, entry.Replaces, asked.Cancellation))),

        Address.Post("entries/{id:guid}/undo", asked =>
            Reply.WithNothing(_commands.UndoAsync(asked.HouseholdId, asked.Id(), asked.Cancellation))),
    ];

    /// <summary>Excel only reads accents correctly when the file starts with a byte order mark.</summary>
    /// <param name="asked">Whose entries to export.</param>
    private async Task<string> ExportAsync(Asked asked) => $"\uFEFF{await _export.ExecuteAsync(asked.HouseholdId, asked.Cancellation)}";
}
