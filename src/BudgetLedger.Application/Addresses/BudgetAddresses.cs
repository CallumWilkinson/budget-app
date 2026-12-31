using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Examples;
using BudgetLedger.Application.Ledgers;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Application.Addresses;

internal sealed class BudgetAddresses(ILedgerStore ledgers, TimeProvider clock)
{
    private readonly BudgetCommands _commands = new(ledgers, clock);
    private readonly GetMonthBudget _budget = new(ledgers);
    private readonly ExampleCommands _examples = new(ledgers, clock);

    public IEnumerable<Address> All =>
    [
        Address.Post("examples", asked =>
            Reply.WithNothing(_examples.AddAsync(asked.HouseholdId, asked.Cancellation))),

        Address.Post("examples/clear", asked =>
            Reply.WithNothing(_examples.ClearAsync(asked.HouseholdId, asked.Cancellation))),

        Address.Get("budget/{month}", asked =>
            Reply.With(_budget.ExecuteAsync(asked.HouseholdId, asked.Month(), asked.Cancellation))),

        Address.Post<EnvelopeAmount>("budget/{month}/assign", (asked, money) =>
            Reply.WithNothing(_commands.AssignAsync(asked.HouseholdId, money.EnvelopeId, asked.Month(), money.Amount, asked.Cancellation))),

        Address.Post<EnvelopeAmounts>("budget/{month}/assign-many", (asked, money) =>
            Reply.WithNothing(_commands.AssignManyAsync(asked.HouseholdId, asked.Month(), [.. money.Envelopes.OfType<EnvelopeAmount>().Select(each => (each.EnvelopeId, each.Amount))], asked.Cancellation))),

        Address.Post("budget/{month}/same-as-last-month", asked =>
            Reply.WithNothing(_commands.AssignSameAsLastMonthAsync(asked.HouseholdId, asked.Month(), asked.Cancellation))),

        Address.Post("budget/{month}/goals", asked =>
            Reply.WithNothing(_commands.AssignToGoalsAsync(asked.HouseholdId, asked.Month(), asked.Cancellation))),

        Address.Post("budget/{month}/cover-overspending", asked =>
            Reply.WithNothing(_commands.CoverOverspendingAsync(asked.HouseholdId, asked.Month(), asked.Cancellation))),

        Address.Post<EnvelopeAmount>("budget/{month}/take-back", (asked, money) =>
            Reply.WithNothing(_commands.TakeBackAsync(asked.HouseholdId, money.EnvelopeId, asked.Month(), money.Amount, asked.Cancellation))),

        Address.Post<MoveAmount>("budget/{month}/move", (asked, money) =>
            Reply.WithNothing(_commands.MoveAsync(asked.HouseholdId, money.FromEnvelopeId, money.ToEnvelopeId, asked.Month(), money.Amount, asked.Cancellation))),
    ];
}
