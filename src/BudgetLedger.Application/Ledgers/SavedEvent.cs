using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Ledgers;

/// <summary>
/// Something that happened to a ledger, with when and who.
/// </summary>
/// <param name="SavedAt">When it was saved.</param>
/// <param name="Event">What happened.</param>
/// <param name="By">The email address of whoever did it, when that is known.</param>
public sealed record SavedEvent(DateTimeOffset SavedAt, LedgerEvent Event, string? By);
