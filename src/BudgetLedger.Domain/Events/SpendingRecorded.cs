namespace BudgetLedger.Domain.Events;

public sealed record SpendingRecorded(Guid EntryId, Guid AccountId, Guid EnvelopeId, Money Amount, DateOnly Date, string Description, Guid? SplitId = null) : LedgerEvent;
