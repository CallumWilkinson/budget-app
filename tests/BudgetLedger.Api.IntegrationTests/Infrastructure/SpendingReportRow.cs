namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record SpendingReportRow(long Income, long Spent, EnvelopeSpendingRow[] Envelopes);
