using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Ledgers;

public sealed record SavedEvent(DateTimeOffset SavedAt, LedgerEvent Event);
