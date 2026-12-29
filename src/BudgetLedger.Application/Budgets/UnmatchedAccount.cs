namespace BudgetLedger.Application.Budgets;

/// <summary>
/// An account that a bank file made. The file says what came in and went out, but not what was there.
/// </summary>
/// <param name="Id">Identifies the account.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="LastDay">The day of its last entry. The bank's balance at the end of that day is the one to ask for.</param>
public sealed record UnmatchedAccount(Guid Id, string Name, DateOnly LastDay);
