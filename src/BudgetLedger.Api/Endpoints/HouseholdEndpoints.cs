using System.Security.Claims;
using BudgetLedger.Infrastructure.Users;

namespace BudgetLedger.Api.Endpoints;

public static class HouseholdEndpoints
{
    public static void MapHouseholdEndpoints(this IEndpointRouteBuilder api)
    {
        var household = api.MapGroup("/household");

        household.MapGet("/people", (ClaimsPrincipal user, Invites invites, CancellationToken cancellationToken) =>
            invites.PeopleAsync(user.HouseholdId(), cancellationToken));

        household.MapPost("/invite", async (ClaimsPrincipal user, Invites invites, CancellationToken cancellationToken) =>
            new NewInvite(await invites.CreateAsync(user.HouseholdId(), cancellationToken)));
    }

    internal sealed record NewInvite(string Invite);
}
