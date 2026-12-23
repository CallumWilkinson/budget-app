namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record BudgetRow(long Unassigned, long CanAssign, IReadOnlyList<EnvelopeRow> Envelopes);
