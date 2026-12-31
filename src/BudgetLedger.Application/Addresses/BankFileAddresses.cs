using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Application.Addresses;

internal sealed class BankFileAddresses(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock)
{
    private readonly PreviewImport _preview = new(entries, ledgers, clock);
    private readonly ImportCommand _import = new(ledgers, clock);
    private readonly SortBankFile _sort = new(entries, ledgers, clock);
    private readonly ListShops _shops = new(entries, ledgers);
    private readonly MoveShop _move = new(entries, ledgers, clock);

    public IEnumerable<Address> All =>
    [
        Address.Post<BankCsv>("accounts/{accountId:guid}/import/preview", (asked, file) =>
            Reply.With(_preview.ExecuteAsync(asked.HouseholdId, asked.Id("accountId"), file.Csv, file.MoneyOutIsPlus, asked.Cancellation))),

        Address.Post<ChosenRows>("accounts/{accountId:guid}/import", (asked, chosen) =>
            Reply.WithNothing(_import.ExecuteAsync(asked.HouseholdId, asked.Id("accountId"), [.. chosen.Rows.OfType<ImportRow>()], asked.Cancellation))),

        Address.Post<FileToSort>("bank-file", (asked, file) =>
            Reply.With(_sort.ExecuteAsync(asked.HouseholdId, file.AccountId, file.Csv, file.MoneyOutIsPlus, asked.Cancellation))),

        Address.Get("shops", asked =>
            Reply.With(_shops.ExecuteAsync(asked.HouseholdId, asked.Cancellation))),

        Address.Put<SortedShop>("shops", (asked, shop) =>
            Reply.WithNothing(_move.ExecuteAsync(asked.HouseholdId, shop.Shop, shop.Category, asked.Cancellation))),
    ];
}
