using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Local.Routes;

internal sealed class BankFileRoutes(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock) : IRoutes
{
    private readonly SortBankFile _sort = new(entries, ledgers, clock);
    private readonly ListShops _shops = new(entries, ledgers);
    private readonly MoveShop _move = new(entries, ledgers, clock);

    public Task<Reply> Answer(LocalRequest request) => (request.Method, request.Path) switch
    {
        ("POST", ["bank-file"]) => Sort(request.Body<FileToSort>()),
        ("GET", ["shops"]) => Reply.With(_shops.ExecuteAsync(Household.Id, CancellationToken.None)),
        ("PUT", ["shops"]) => Move(request.Body<SortedShop>()),
        _ => throw new UnknownAddressException(),
    };

    private Task<Reply> Sort(FileToSort file) =>
        Reply.With(_sort.ExecuteAsync(Household.Id, file.AccountId, file.Csv, file.MoneyOutIsPlus, CancellationToken.None));

    private Task<Reply> Move(SortedShop shop) =>
        Reply.WithNothing(_move.ExecuteAsync(Household.Id, shop.Shop, shop.Category, CancellationToken.None));
}
