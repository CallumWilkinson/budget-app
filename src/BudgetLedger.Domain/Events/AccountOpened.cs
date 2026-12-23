namespace BudgetLedger.Domain.Events;

public sealed record AccountOpened(Guid AccountId, string Name, Money OpeningBalance, DateOnly OpenedOn) : LedgerEvent;
