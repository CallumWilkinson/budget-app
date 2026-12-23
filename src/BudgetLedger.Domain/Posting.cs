namespace BudgetLedger.Domain;

/// <summary>
/// One change to the balance of one account or one envelope. Every event that touches money becomes one or two of these.
/// </summary>
/// <param name="EntryId">The entry that caused it, so that it can be undone; null for opening balances and budgeting.</param>
/// <param name="AccountId">The account that changed, or null.</param>
/// <param name="EnvelopeId">The envelope that changed, or null.</param>
/// <param name="Date">When it counts from; the first of the month for budgeting.</param>
/// <param name="Amount">Positive for money in, negative for money out.</param>
internal sealed record Posting(Guid? EntryId, Guid? AccountId, Guid? EnvelopeId, DateOnly Date, Money Amount);
