using System.Security.Claims;
using BudgetLedger.Application;
using BudgetLedger.Application.LookingBack;
using BudgetLedger.Application.Reports;

namespace BudgetLedger.Api.Endpoints;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/spending/{month}", (Month month, ClaimsPrincipal user, GetSpendingReport query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), month.FirstDay, cancellationToken));

        api.MapGet("/spending/{month}/{envelopeId:guid}", (Month month, Guid envelopeId, ClaimsPrincipal user, GetSpendingReport query, CancellationToken cancellationToken) =>
            query.ForEnvelopeAsync(user.HouseholdId(), envelopeId, month.FirstDay, cancellationToken));

        api.MapGet("/years/{lastMonth}", (Month lastMonth, ClaimsPrincipal user, GetSpendingReport query, CancellationToken cancellationToken) =>
            query.ForYearAsync(user.HouseholdId(), lastMonth.FirstDay, cancellationToken));

        api.MapGet("/history/{day}", (DateOnly day, ClaimsPrincipal user, LookBack query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), day, cancellationToken));

        api.MapGet("/changes", (ClaimsPrincipal user, ListChanges query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), cancellationToken));
    }
}
