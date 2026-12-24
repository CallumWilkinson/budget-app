using BudgetLedger.Application;
using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Examples;
using BudgetLedger.Application.Ledgers;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Local.Routes;

internal sealed class BudgetRoutes(ILedgerStore ledgers, TimeProvider clock) : IRoutes
{
    private readonly BudgetCommands _commands = new(ledgers, clock);
    private readonly GetMonthBudget _budget = new(ledgers);
    private readonly ExampleCommands _examples = new(ledgers, clock);

    public Task<Reply> Answer(LocalRequest request) => (request.Method, request.Path) switch
    {
        ("POST", ["examples"]) => Reply.WithNothing(_examples.AddAsync(Household.Id, CancellationToken.None)),
        ("POST", ["examples", "clear"]) => Reply.WithNothing(_examples.ClearAsync(Household.Id, CancellationToken.None)),
        ("GET", ["budget", var month]) => Reply.With(_budget.ExecuteAsync(Household.Id, Month.FirstDayOf(month), CancellationToken.None)),
        ("POST", ["budget", var month, var action]) => Change(Month.FirstDayOf(month), action, request),
        _ => throw new UnknownAddressException(),
    };

    private Task<Reply> Change(DateOnly month, string action, LocalRequest request) => action switch
    {
        "assign" => Assign(month, request.Body<EnvelopeAmount>()),
        "assign-many" => AssignMany(month, request.Body<EnvelopeAmounts>()),
        "same-as-last-month" => Reply.WithNothing(_commands.AssignSameAsLastMonthAsync(Household.Id, month, CancellationToken.None)),
        "goals" => Reply.WithNothing(_commands.AssignToGoalsAsync(Household.Id, month, CancellationToken.None)),
        "cover-overspending" => Reply.WithNothing(_commands.CoverOverspendingAsync(Household.Id, month, CancellationToken.None)),
        "take-back" => TakeBack(month, request.Body<EnvelopeAmount>()),
        "move" => Move(month, request.Body<MoveAmount>()),
        _ => throw new UnknownAddressException(),
    };

    private Task<Reply> Assign(DateOnly month, EnvelopeAmount money) =>
        Reply.WithNothing(_commands.AssignAsync(Household.Id, money.EnvelopeId, month, money.Amount, CancellationToken.None));

    private Task<Reply> AssignMany(DateOnly month, EnvelopeAmounts money) =>
        Reply.WithNothing(_commands.AssignManyAsync(Household.Id, month, [.. money.Envelopes.OfType<EnvelopeAmount>().Select(each => (each.EnvelopeId, each.Amount))], CancellationToken.None));

    private Task<Reply> TakeBack(DateOnly month, EnvelopeAmount money) =>
        Reply.WithNothing(_commands.TakeBackAsync(Household.Id, money.EnvelopeId, month, money.Amount, CancellationToken.None));

    private Task<Reply> Move(DateOnly month, MoveAmount money) =>
        Reply.WithNothing(_commands.MoveAsync(Household.Id, money.FromEnvelopeId, money.ToEnvelopeId, month, money.Amount, CancellationToken.None));
}
