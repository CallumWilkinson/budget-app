using System.Security.Claims;
using BudgetLedger.Application.Envelopes;

namespace BudgetLedger.Api.Endpoints;

public static class EnvelopeEndpoints
{
    public static void MapEnvelopeEndpoints(this IEndpointRouteBuilder api)
    {
        var envelopes = api.MapGroup("/envelopes");

        envelopes.MapPost("/", async (Named envelope, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            new Created(await commands.CreateAsync(user.HouseholdId(), envelope.Name, cancellationToken)));

        envelopes.MapPut("/{id:guid}/name", (Guid id, Named renamed, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.RenameAsync(user.HouseholdId(), id, renamed.Name, cancellationToken));

        envelopes.MapPost("/{id:guid}/archive", (Guid id, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.ArchiveAsync(user.HouseholdId(), id, cancellationToken));
    }
}
