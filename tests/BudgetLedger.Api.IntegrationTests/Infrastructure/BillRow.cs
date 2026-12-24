namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record BillRow(string Name, long Amount, DateOnly Due, string Every, string Account, string? Envelope);
