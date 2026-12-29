using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Application.PutAway;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Local.Routes;

internal sealed class AccountRoutes(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock) : IRoutes
{
    private readonly AccountCommands _commands = new(ledgers, clock);
    private readonly ListAccounts _list = new(ledgers);
    private readonly ListPutAway _putAway = new(ledgers);
    private readonly PreviewImport _preview = new(entries, ledgers, clock);
    private readonly ImportCommand _import = new(ledgers, clock);

    public Task<Reply> Answer(LocalRequest request) => (request.Method, request.Path) switch
    {
        ("GET", ["accounts"]) => Reply.With(_list.ExecuteAsync(Household.Id, CancellationToken.None)),
        ("POST", ["accounts"]) => Open(request.Body<NewAccount>()),
        ("PUT", ["accounts", var id, "name"]) => Reply.WithNothing(_commands.RenameAsync(Household.Id, LocalRequest.Id(id), request.Body<Named>().Name, CancellationToken.None)),
        ("PUT", ["accounts", var id, "balance"]) => Reply.WithNothing(_commands.CorrectBalanceAsync(Household.Id, LocalRequest.Id(id), request.Body<ActualBalance>().Balance, CancellationToken.None)),
        ("POST", ["accounts", var id, "start"]) => Start(LocalRequest.Id(id), request.Body<StartingBalance>()),
        ("POST", ["accounts", var id, "close"]) => Reply.WithNothing(_commands.CloseAsync(Household.Id, LocalRequest.Id(id), CancellationToken.None)),
        ("POST", ["accounts", var id, "reopen"]) => Reply.WithNothing(_commands.ReopenAsync(Household.Id, LocalRequest.Id(id), CancellationToken.None)),
        ("POST", ["accounts", var id, "import", "preview"]) => Preview(LocalRequest.Id(id), request.Body<BankCsv>()),
        ("POST", ["accounts", var id, "import"]) => Reply.WithNothing(_import.ExecuteAsync(Household.Id, LocalRequest.Id(id), [.. request.Body<ChosenRows>().Rows.OfType<ImportRow>()], CancellationToken.None)),
        ("GET", ["put-away"]) => Reply.With(_putAway.ExecuteAsync(Household.Id, CancellationToken.None)),
        _ => throw new UnknownAddressException(),
    };

    private Task<Reply> Open(NewAccount account) =>
        Reply.WithId(_commands.OpenAsync(Household.Id, account.Name, account.OpeningBalance, account.OpenedOn, CancellationToken.None));

    private Task<Reply> Start(Guid accountId, StartingBalance start) =>
        Reply.WithNothing(_commands.StartFromAsync(Household.Id, accountId, start.Balance, start.LastDay, CancellationToken.None));

    private Task<Reply> Preview(Guid accountId, BankCsv file) =>
        Reply.With(_preview.ExecuteAsync(Household.Id, accountId, file.Csv, file.MoneyOutIsPlus, CancellationToken.None));
}
