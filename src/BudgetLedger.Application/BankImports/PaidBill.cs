namespace BudgetLedger.Application.BankImports;

/// <summary>
/// The bill, or regular income, that a line of a bank's file is for.
/// </summary>
/// <param name="Id">Identifies the bill.</param>
/// <param name="Due">When it was due next when the household looked, so that nobody pays the same one twice.</param>
public sealed record PaidBill(Guid Id, DateOnly Due);
