namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record PutAwayRows(IReadOnlyList<PutAwayRow> Accounts, IReadOnlyList<PutAwayRow> Envelopes);
