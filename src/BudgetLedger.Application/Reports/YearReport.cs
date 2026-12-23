using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

/// <summary>
/// Where the money went in twelve months.
/// </summary>
/// <param name="Income">What came in, without opening balances and corrections.</param>
/// <param name="Spent">What was spent, less refunds.</param>
/// <param name="Envelopes">The same twelve months by envelope, with the most spent first.</param>
public sealed record YearReport(Money Income, Money Spent, IReadOnlyList<EnvelopeSpending> Envelopes);
