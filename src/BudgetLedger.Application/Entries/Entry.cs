using BudgetLedger.Domain;

namespace BudgetLedger.Application.Entries;

/// <summary>
/// Read model: one income, spending, refund, transfer or correction that still counts. Undone entries are removed.
/// </summary>
/// <param name="Id">Identifies the entry, for undoing it.</param>
/// <param name="HouseholdId">Whose entry it is.</param>
/// <param name="Kind">What sort of entry it is.</param>
/// <param name="Date">When the money moved.</param>
/// <param name="Amount">How much. Only a correction can be negative, when it lowered the balance.</param>
/// <param name="Description">What the household wrote about it.</param>
/// <param name="AccountId">The account the money moved in or out of; for a transfer, the one it left.</param>
/// <param name="ToAccountId">For a transfer, the account the money arrived in.</param>
/// <param name="EnvelopeId">For spending and refunds, the envelope.</param>
/// <param name="SplitId">The same for every part of one purchase that was split between envelopes.</param>
public sealed record Entry(
    Guid Id,
    Guid HouseholdId,
    EntryKind Kind,
    DateOnly Date,
    Money Amount,
    string Description,
    Guid AccountId,
    Guid? ToAccountId = null,
    Guid? EnvelopeId = null,
    Guid? SplitId = null);
