namespace BudgetLedger.Domain.Events;

/// <summary>
/// Something that happened in the household's budget. Events are stored forever and never changed.
/// Amounts are always positive, except an opening balance; a Month is always the month's first day.
/// </summary>
public abstract record LedgerEvent;
