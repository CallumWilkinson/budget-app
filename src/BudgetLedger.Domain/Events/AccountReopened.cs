namespace BudgetLedger.Domain.Events;

public sealed record AccountReopened(Guid AccountId) : LedgerEvent;
