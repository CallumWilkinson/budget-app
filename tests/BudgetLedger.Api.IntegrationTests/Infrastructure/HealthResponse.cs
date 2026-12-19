using System.Net;

namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

/// <summary>
/// What the health endpoint answered: the HTTP status code and the reported status text.
/// </summary>
/// <param name="StatusCode">The HTTP status code of the response.</param>
/// <param name="Status">The response body, such as "Healthy" or "Unhealthy".</param>
public sealed record HealthResponse(HttpStatusCode StatusCode, string Status);
