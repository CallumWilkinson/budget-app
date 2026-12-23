namespace BudgetLedger.Domain.Events;

public sealed record IncomeRecorded(Guid EntryId, Guid AccountId, Money Amount, DateOnly Date, string Description) : LedgerEvent;
