namespace BudgetLedger.Domain.Events;

public sealed record EnvelopeNoted(Guid EnvelopeId, string Note) : LedgerEvent;
