namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Every shop a household spent money at, and where that spending can go.
/// </summary>
/// <param name="Shops">The shops that aren't sorted yet first, then the ones where the most was spent.</param>
/// <param name="Categories">The names of all envelopes, and of the ones that this app would make.</param>
public sealed record ShopList(IReadOnlyList<ShopSpending> Shops, IReadOnlyList<string> Categories);
