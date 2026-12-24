using BudgetLedger.Domain;

namespace BudgetLedger.Application.Entries;

/// <summary>
/// What one envelope pays of a purchase that is split between several.
/// </summary>
/// <param name="EnvelopeId">The envelope.</param>
/// <param name="Amount">Its part of the price.</param>
public sealed record SplitPart(Guid EnvelopeId, Money Amount);
