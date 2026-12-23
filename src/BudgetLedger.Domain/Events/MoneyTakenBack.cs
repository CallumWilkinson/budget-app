namespace BudgetLedger.Domain.Events;

public sealed record MoneyTakenBack(Guid EnvelopeId, DateOnly Month, Money Amount) : LedgerEvent;
