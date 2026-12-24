using BudgetLedger.Application;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Local.Routes;

internal sealed class EntryRoutes(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock) : IRoutes
{
    private readonly EntryCommands _commands = new(ledgers, clock);
    private readonly ListEntries _list = new(entries, ledgers);
    private readonly FindEntries _find = new(new ListEntries(entries, ledgers));
    private readonly ExportEntries _export = new(new ListEntries(entries, ledgers));

    public Task<Reply> Answer(LocalRequest request) => (request.Method, request.Path) switch
    {
        ("GET", ["entries", "find"]) => Reply.With(_find.ExecuteAsync(Household.Id, request.Asked("text"), CancellationToken.None)),
        // Excel only reads accents correctly when the file starts with a byte order mark.
        ("GET", ["entries", "export"]) => Reply.WithFile("text/csv", Export()),
        ("GET", ["entries", var month]) => List(Month.FirstDayOf(month)),
        ("POST", ["entries", "income"]) => Record(request.Body<NewIncome>()),
        ("POST", ["entries", "spending"]) => Record(request.Body<NewSpending>()),
        ("POST", ["entries", "split"]) => Record(request.Body<SplitPurchase>()),
        ("POST", ["entries", "refund"]) => RecordRefund(request.Body<NewSpending>()),
        ("POST", ["entries", "transfer"]) => Record(request.Body<NewTransfer>()),
        ("POST", ["entries", var id, "undo"]) => Reply.WithNothing(_commands.UndoAsync(Household.Id, LocalRequest.Id(id), CancellationToken.None)),
        _ => throw new UnknownAddressException(),
    };

    private async Task<string> Export() => $"\uFEFF{await _export.ExecuteAsync(Household.Id, CancellationToken.None)}";

    private Task<Reply> List(DateOnly month) =>
        Reply.With(_list.ExecuteAsync(Household.Id, month, month.AddMonths(1).AddDays(-1), CancellationToken.None));

    private Task<Reply> Record(NewIncome entry) =>
        Reply.WithId(_commands.RecordIncomeAsync(Household.Id, entry.AccountId, entry.Amount, entry.Date, entry.Description, entry.Replaces, CancellationToken.None));

    private Task<Reply> Record(NewSpending entry) =>
        Reply.WithId(_commands.RecordSpendingAsync(Household.Id, entry.AccountId, entry.EnvelopeId, entry.Amount, entry.Date, entry.Description, entry.Replaces, CancellationToken.None));

    private Task<Reply> Record(SplitPurchase purchase) =>
        Reply.WithNothing(_commands.SplitSpendingAsync(Household.Id, purchase.AccountId, purchase.Date, purchase.Description, [.. purchase.Parts.OfType<SplitPart>()], CancellationToken.None));

    private Task<Reply> RecordRefund(NewSpending entry) =>
        Reply.WithId(_commands.RecordRefundAsync(Household.Id, entry.AccountId, entry.EnvelopeId, entry.Amount, entry.Date, entry.Description, entry.Replaces, CancellationToken.None));

    private Task<Reply> Record(NewTransfer entry) =>
        Reply.WithId(_commands.RecordTransferAsync(Household.Id, entry.FromAccountId, entry.ToAccountId, entry.Amount, entry.Date, entry.Description, entry.Replaces, CancellationToken.None));
}
