namespace BudgetLedger.Domain.Events;

public sealed record TransferRecorded(Guid EntryId, Guid FromAccountId, Guid ToAccountId, Money Amount, DateOnly Date, string Description) : LedgerEvent;
