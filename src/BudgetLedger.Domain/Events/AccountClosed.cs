namespace BudgetLedger.Domain.Events;

public sealed record AccountClosed(Guid AccountId) : LedgerEvent;
