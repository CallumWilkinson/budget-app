namespace BudgetLedger.Domain.Events;

public sealed record MoneyAssigned(Guid EnvelopeId, DateOnly Month, Money Amount) : LedgerEvent;
