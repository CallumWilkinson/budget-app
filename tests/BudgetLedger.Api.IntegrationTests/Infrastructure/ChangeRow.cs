namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record ChangeRow(int Number, DateTimeOffset SavedAt, string Text, string? By);
