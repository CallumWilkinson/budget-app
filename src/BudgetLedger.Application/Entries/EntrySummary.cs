using BudgetLedger.Domain;

namespace BudgetLedger.Application.Entries;

public sealed record EntrySummary(
    Guid Id,
    EntryKind Kind,
    DateOnly Date,
    Money Amount,
    string Description,
    string Account,
    string? ToAccount,
    string? Envelope,
    Guid AccountId,
    Guid? ToAccountId,
    Guid? EnvelopeId);
