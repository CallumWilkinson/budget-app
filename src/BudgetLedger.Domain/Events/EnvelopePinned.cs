namespace BudgetLedger.Domain.Events;

public sealed record EnvelopePinned(Guid EnvelopeId, bool IsPinned) : LedgerEvent;
