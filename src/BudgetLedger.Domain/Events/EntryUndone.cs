namespace BudgetLedger.Domain.Events;

public sealed record EntryUndone(Guid EntryId) : LedgerEvent;
