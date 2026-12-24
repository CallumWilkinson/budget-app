using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// What a household spent at one shop, over all visits.
/// </summary>
/// <param name="Name">The shop.</param>
/// <param name="Category">The name of the envelope that its last visit came out of.</param>
/// <param name="Visits">How many entries it has.</param>
/// <param name="Spent">What they came to, less refunds.</param>
public sealed record ShopSpending(string Name, string Category, int Visits, Money Spent);
