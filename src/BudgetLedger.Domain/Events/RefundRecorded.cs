namespace BudgetLedger.Domain.Events;

public sealed record RefundRecorded(Guid EntryId, Guid AccountId, Guid EnvelopeId, Money Amount, DateOnly Date, string Description) : LedgerEvent;
