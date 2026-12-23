namespace BudgetLedger.Domain.Events;

public sealed record MoneyMoved(Guid FromEnvelopeId, Guid ToEnvelopeId, DateOnly Month, Money Amount) : LedgerEvent;
