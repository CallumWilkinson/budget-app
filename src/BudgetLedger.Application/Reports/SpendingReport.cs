namespace BudgetLedger.Application.Reports;

/// <summary>
/// Where the money went.
/// </summary>
/// <param name="Months">The last few months, oldest first, ending with the month asked for.</param>
/// <param name="Envelopes">The month asked for, by envelope, with the most spent first.</param>
public sealed record SpendingReport(IReadOnlyList<MonthSpending> Months, IReadOnlyList<EnvelopeSpending> Envelopes);
