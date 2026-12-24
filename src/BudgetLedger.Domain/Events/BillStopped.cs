namespace BudgetLedger.Domain.Events;

public sealed record BillStopped(Guid BillId) : LedgerEvent;
