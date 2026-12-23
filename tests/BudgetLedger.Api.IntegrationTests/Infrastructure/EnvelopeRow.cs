namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record EnvelopeRow(string Name, long CarriedOver, long Assigned, long Spent, long Left, long CanTake);
