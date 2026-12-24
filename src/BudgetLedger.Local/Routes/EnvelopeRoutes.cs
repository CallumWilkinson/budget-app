using BudgetLedger.Application.Envelopes;
using BudgetLedger.Application.Ledgers;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Local.Routes;

internal sealed class EnvelopeRoutes(ILedgerStore ledgers, TimeProvider clock) : IRoutes
{
    private readonly EnvelopeCommands _commands = new(ledgers, clock);

    public Task<Reply> Answer(LocalRequest request) => (request.Method, request.Path) switch
    {
        ("POST", ["envelopes"]) => Reply.WithId(_commands.CreateAsync(Household.Id, request.Body<Named>().Name, CancellationToken.None)),
        ("POST", ["envelopes", "many"]) => Reply.WithNothing(_commands.CreateManyAsync(Household.Id, [.. request.Body<NewEnvelopes>().Envelopes.OfType<NewEnvelope>()], CancellationToken.None)),
        ("PUT", ["envelopes", var id, "name"]) => Reply.WithNothing(_commands.RenameAsync(Household.Id, LocalRequest.Id(id), request.Body<Named>().Name, CancellationToken.None)),
        ("PUT", ["envelopes", var id, "goal"]) => SetGoal(LocalRequest.Id(id), request.Body<NewGoal>()),
        ("PUT", ["envelopes", var id, "group"]) => Reply.WithNothing(_commands.GroupAsync(Household.Id, LocalRequest.Id(id), request.Body<Named>().Name, CancellationToken.None)),
        ("PUT", ["envelopes", var id, "note"]) => Reply.WithNothing(_commands.NoteAsync(Household.Id, LocalRequest.Id(id), request.Body<Note>().Text, CancellationToken.None)),
        ("PUT", ["envelopes", var id, "pin"]) => Reply.WithNothing(_commands.PinAsync(Household.Id, LocalRequest.Id(id), request.Body<Pin>().IsPinned, CancellationToken.None)),
        ("POST", ["envelopes", var id, "archive"]) => Reply.WithNothing(_commands.ArchiveAsync(Household.Id, LocalRequest.Id(id), CancellationToken.None)),
        ("POST", ["envelopes", var id, "restore"]) => Reply.WithNothing(_commands.RestoreAsync(Household.Id, LocalRequest.Id(id), CancellationToken.None)),
        _ => throw new UnknownAddressException(),
    };

    private Task<Reply> SetGoal(Guid id, NewGoal goal) =>
        Reply.WithNothing(_commands.SetGoalAsync(Household.Id, id, goal.Goal, goal.By, CancellationToken.None));
}
