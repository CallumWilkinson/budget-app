using System.Security.Claims;
using BudgetLedger.Application;
using BudgetLedger.Application.Envelopes;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Api.Endpoints;

public static class EnvelopeEndpoints
{
    public static void MapEnvelopeEndpoints(this IEndpointRouteBuilder api)
    {
        var envelopes = api.MapGroup("/envelopes");

        envelopes.MapPost("/", async (Named envelope, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            new Created(await commands.CreateAsync(user.HouseholdId(), envelope.Name, cancellationToken)));

        envelopes.MapPost("/many", (NewEnvelopes many, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.CreateManyAsync(user.HouseholdId(), [.. many.Envelopes.OfType<NewEnvelope>()], cancellationToken));

        envelopes.MapPut("/{id:guid}/name", (Guid id, Named renamed, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.RenameAsync(user.HouseholdId(), id, renamed.Name, cancellationToken));

        envelopes.MapPut("/{id:guid}/goal", (Guid id, NewGoal goal, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.SetGoalAsync(user.HouseholdId(), id, goal.Goal, goal.By, cancellationToken));

        envelopes.MapPut("/{id:guid}/group", (Guid id, Named group, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.GroupAsync(user.HouseholdId(), id, group.Name, cancellationToken));

        envelopes.MapPut("/{id:guid}/note", (Guid id, Note note, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.NoteAsync(user.HouseholdId(), id, note.Text, cancellationToken));

        envelopes.MapPut("/{id:guid}/pin", (Guid id, Pin pin, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.PinAsync(user.HouseholdId(), id, pin.IsPinned, cancellationToken));

        envelopes.MapPost("/{id:guid}/archive", (Guid id, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.ArchiveAsync(user.HouseholdId(), id, cancellationToken));

        envelopes.MapPost("/{id:guid}/restore", (Guid id, ClaimsPrincipal user, EnvelopeCommands commands, CancellationToken cancellationToken) =>
            commands.RestoreAsync(user.HouseholdId(), id, cancellationToken));
    }
}
