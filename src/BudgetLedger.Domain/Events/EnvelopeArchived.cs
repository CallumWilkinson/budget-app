namespace BudgetLedger.Domain.Events;

public sealed record EnvelopeArchived(Guid EnvelopeId) : LedgerEvent;
