using BudgetLedger.Domain;

namespace BudgetLedger.Application.Accounts;

public sealed record AccountSummary(Guid Id, string Name, DateOnly OpenedOn, Money Balance);
