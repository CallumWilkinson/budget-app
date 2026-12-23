namespace BudgetLedger.Domain.Events;

public sealed record EnvelopeRenamed(Guid EnvelopeId, string Name) : LedgerEvent;
