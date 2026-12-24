using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

/// <summary>
/// Where the money went.
/// </summary>
/// <param name="Income">What came in during the month asked for, without opening balances and corrections.</param>
/// <param name="Spent">What was spent in it, less refunds.</param>
/// <param name="Months">What was spent in the last few months, oldest first, ending with the month asked for.</param>
/// <param name="Balances">What was in all accounts at the end of each of those months.</param>
/// <param name="Envelopes">The month asked for, by envelope, with the most spent first.</param>
public sealed record SpendingReport(Money Income, Money Spent, IReadOnlyList<MonthTotal> Months, IReadOnlyList<MonthTotal> Balances, IReadOnlyList<EnvelopeSpending> Envelopes);
