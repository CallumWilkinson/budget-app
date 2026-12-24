namespace BudgetLedger.Domain.Events;

public sealed record BillPaid(Guid BillId, Guid EntryId, Money Amount) : LedgerEvent;
