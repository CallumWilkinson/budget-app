using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// One date on which a bill or regular income is due.
/// </summary>
/// <param name="Date">When it is due, or today when it is late.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="Change">Positive for money that comes in, negative for a bill.</param>
/// <param name="Balance">What the account will hold after it.</param>
public sealed record ComingUp(DateOnly Date, string Name, Money Change, Money Balance);
