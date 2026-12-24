namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record ImportRow(Guid Id, DateOnly Date, long Amount, string Description, string Status, Guid? EnvelopeId, Guid? BillId = null);
