using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// A line of a bank's file that the household wants recorded.
/// </summary>
/// <param name="Id">The ID it had in the preview.</param>
/// <param name="Date">When the money moved.</param>
/// <param name="Amount">Positive for money in, negative for money out.</param>
/// <param name="Description">What the bank wrote about it.</param>
/// <param name="EnvelopeId">The envelope it was spent from or refunded to.</param>
/// <param name="OtherAccountId">For a transfer, the account at the other end.</param>
/// <param name="Bill">The bill it paid, which says the envelope itself.</param>
public sealed record ImportRow(Guid Id, DateOnly Date, Money Amount, string Description, Guid? EnvelopeId = null, Guid? OtherAccountId = null, PaidBill? Bill = null);
