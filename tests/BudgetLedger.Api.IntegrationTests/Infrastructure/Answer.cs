using System.Net;

namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

public sealed record Answer(HttpStatusCode StatusCode, string? Detail);
