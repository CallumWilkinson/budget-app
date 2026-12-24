using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// Something that was paid or came in regularly, and that was never a bill.
/// </summary>
/// <param name="Name">What the last entry said, as much as fits in the name of a bill.</param>
/// <param name="Amount">How much it was every time.</param>
/// <param name="Due">When it should come next.</param>
/// <param name="Every">How often it came.</param>
/// <param name="AccountId">The account it was paid from or into.</param>
/// <param name="EnvelopeId">The envelope it was last paid from, or null for money that comes in.</param>
public sealed record RegularPayment(string Name, Money Amount, DateOnly Due, BillFrequency Every, Guid AccountId, Guid? EnvelopeId);
