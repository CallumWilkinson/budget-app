namespace BudgetLedger.Domain.Events;

public sealed record EnvelopeGrouped(Guid EnvelopeId, string Group) : LedgerEvent;
