namespace BudgetLedger.Domain.Events;

public sealed record AccountRenamed(Guid AccountId, string Name) : LedgerEvent;
