namespace BudgetLedger.Domain;

/// <summary>
/// Somewhere the household's money is: a bank account, cash, or a credit card (which goes below zero).
/// </summary>
/// <param name="Id">Identifies the account in events.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="OpenedOn">When its opening balance was true; entries can't be older.</param>
/// <param name="IsClosed">Whether it is closed, which leaves it at $0 for good.</param>
public sealed record Account(Guid Id, string Name, DateOnly OpenedOn, bool IsClosed = false);
