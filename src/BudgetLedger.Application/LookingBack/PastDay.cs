using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.Budgets;

namespace BudgetLedger.Application.LookingBack;

/// <summary>
/// What the app showed at the end of a day.
/// </summary>
/// <param name="Accounts">The accounts that were open.</param>
/// <param name="Budget">The budget for that month, as it was then.</param>
public sealed record PastDay(IReadOnlyList<AccountSummary> Accounts, MonthBudget Budget);
