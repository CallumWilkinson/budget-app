namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record EnvelopeSpendingRow(string Name, long Spent, long SpentMonthBefore);
