namespace BudgetLedger.Domain.Events;

public sealed record EnvelopeGoalSet(Guid EnvelopeId, Money Goal) : LedgerEvent;
