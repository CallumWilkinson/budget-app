namespace BudgetLedger.Domain.Events;

public sealed record BillAdded(Guid BillId, string Name, Guid AccountId, Guid? EnvelopeId, Money Amount, DateOnly FirstDue, BillFrequency Every, Guid? ToAccountId = null) : LedgerEvent;
