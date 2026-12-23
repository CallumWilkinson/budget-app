using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// One line of a bank's file.
/// </summary>
/// <param name="Date">When the money moved.</param>
/// <param name="Amount">Positive for money in, negative for money out.</param>
/// <param name="Description">What the bank wrote about it.</param>
public sealed record BankRow(DateOnly Date, Money Amount, string Description);
