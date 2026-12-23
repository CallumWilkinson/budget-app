namespace BudgetLedger.Domain.Events;

public sealed record EnvelopeCreated(Guid EnvelopeId, string Name) : LedgerEvent;
