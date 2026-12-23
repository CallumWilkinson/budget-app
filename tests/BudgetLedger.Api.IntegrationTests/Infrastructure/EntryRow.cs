namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record EntryRow(string Kind, DateOnly Date, long Amount, string Description, string Account, string? ToAccount, string? Envelope);
