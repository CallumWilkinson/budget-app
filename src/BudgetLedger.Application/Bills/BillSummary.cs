using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// A regular bill, as the household sees it.
/// </summary>
/// <param name="Id">Identifies the bill.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="Amount">What it is expected to cost.</param>
/// <param name="Due">When it is due next.</param>
/// <param name="Every">How often it comes.</param>
/// <param name="LeftThisMonth">What it still costs by the end of this month, with what is late and each time a weekly bill comes.</param>
/// <param name="Account">The account it is paid from.</param>
/// <param name="Envelope">The envelope it is paid from.</param>
/// <param name="AccountId">Identifies the account.</param>
/// <param name="EnvelopeId">Identifies the envelope.</param>
public sealed record BillSummary(Guid Id, string Name, Money Amount, DateOnly Due, BillFrequency Every, Money LeftThisMonth, string Account, string Envelope, Guid AccountId, Guid EnvelopeId);
