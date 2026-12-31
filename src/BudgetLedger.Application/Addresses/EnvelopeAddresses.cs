using BudgetLedger.Application.Envelopes;
using BudgetLedger.Application.Ledgers;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Application.Addresses;

internal sealed class EnvelopeAddresses(ILedgerStore ledgers, TimeProvider clock)
{
    private readonly EnvelopeCommands _commands = new(ledgers, clock);

    public IEnumerable<Address> All =>
    [
        Address.Post<Named>("envelopes", (asked, envelope) =>
            Reply.WithId(_commands.CreateAsync(asked.HouseholdId, envelope.Name, asked.Cancellation))),

        Address.Post<NewEnvelopes>("envelopes/many", (asked, many) =>
            Reply.WithNothing(_commands.CreateManyAsync(asked.HouseholdId, [.. many.Envelopes.OfType<NewEnvelope>()], asked.Cancellation))),

        Address.Put<Named>("envelopes/{id:guid}/name", (asked, renamed) =>
            Reply.WithNothing(_commands.RenameAsync(asked.HouseholdId, asked.Id(), renamed.Name, asked.Cancellation))),

        Address.Put<NewGoal>("envelopes/{id:guid}/goal", (asked, goal) =>
            Reply.WithNothing(_commands.SetGoalAsync(asked.HouseholdId, asked.Id(), goal.Goal, goal.By, asked.Cancellation))),

        Address.Put<Named>("envelopes/{id:guid}/group", (asked, group) =>
            Reply.WithNothing(_commands.GroupAsync(asked.HouseholdId, asked.Id(), group.Name, asked.Cancellation))),

        Address.Post("envelopes/{id:guid}/archive", asked =>
            Reply.WithNothing(_commands.ArchiveAsync(asked.HouseholdId, asked.Id(), asked.Cancellation))),

        Address.Post("envelopes/{id:guid}/restore", asked =>
            Reply.WithNothing(_commands.RestoreAsync(asked.HouseholdId, asked.Id(), asked.Cancellation))),
    ];
}
