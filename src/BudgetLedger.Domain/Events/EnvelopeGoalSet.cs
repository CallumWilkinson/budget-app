namespace BudgetLedger.Domain.Events;

public sealed record EnvelopeGoalSet(Guid EnvelopeId, Money Goal, DateOnly? GoalBy = null) : LedgerEvent;
