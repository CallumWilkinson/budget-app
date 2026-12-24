namespace BudgetLedger.Domain.Events;

public sealed record BillSkipped(Guid BillId) : LedgerEvent;
