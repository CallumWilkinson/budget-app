namespace BudgetLedger.Domain.Events;

/// <summary>
/// The bank's balance and the app's differed, and nobody knew why, so the difference was recorded.
/// </summary>
/// <param name="EntryId">Identifies the correction, for undoing it.</param>
/// <param name="AccountId">The account that was corrected.</param>
/// <param name="Change">What was added to the balance, or taken off when it is negative.</param>
/// <param name="Date">The day it was corrected.</param>
public sealed record BalanceCorrected(Guid EntryId, Guid AccountId, Money Change, DateOnly Date) : LedgerEvent;
