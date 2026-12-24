using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// A regular bill, or money that regularly comes in, as the household sees it.
/// </summary>
/// <param name="Id">Identifies the bill.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="Amount">How much it is expected to be.</param>
/// <param name="Due">When it is due next.</param>
/// <param name="Every">How often it comes.</param>
/// <param name="LeftThisMonth">What is still to be paid, or still to come in, by the end of this month, with what is late and each time a weekly bill comes.</param>
/// <param name="Account">The account it is paid from or into.</param>
/// <param name="Envelope">The envelope it is paid from, or null for money that comes in and for a transfer.</param>
/// <param name="AccountId">Identifies the account.</param>
/// <param name="EnvelopeId">Identifies the envelope, if there is one.</param>
/// <param name="ToAccount">For a transfer, the account it goes to.</param>
/// <param name="ToAccountId">Identifies that account.</param>
public sealed record BillSummary(Guid Id, string Name, Money Amount, DateOnly Due, BillFrequency Every, Money LeftThisMonth, string Account, string? Envelope, Guid AccountId, Guid? EnvelopeId, string? ToAccount, Guid? ToAccountId);
