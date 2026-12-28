namespace BudgetLedger.Application.BankImports;

/// <summary>
/// What some spending was for, which becomes an envelope of that name once there is any.
/// </summary>
/// <param name="Name">Its name, such as "Groceries".</param>
/// <param name="Group">What its envelope goes under.</param>
/// <param name="Chains">Shops with many branches, which count as one shop.</param>
/// <param name="Words">Words that give it away for any other shop.</param>
internal sealed record Category(string Name, string Group, string[] Chains, string[] Words);
