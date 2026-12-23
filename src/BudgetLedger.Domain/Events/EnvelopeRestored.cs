namespace BudgetLedger.Domain.Events;

public sealed record EnvelopeRestored(Guid EnvelopeId) : LedgerEvent;
