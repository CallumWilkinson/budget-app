namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record MonthSpendingRow(DateOnly Month, long Spent);
