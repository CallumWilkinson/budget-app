using System.Security.Claims;
using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Examples;
using BudgetLedger.Domain;

namespace BudgetLedger.Api.Endpoints;

public static class BudgetEndpoints
{
    public static void MapBudgetEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/examples", (ClaimsPrincipal user, ExampleCommands commands, CancellationToken cancellationToken) =>
            commands.AddAsync(user.HouseholdId(), cancellationToken));

        api.MapPost("/examples/clear", (ClaimsPrincipal user, ExampleCommands commands, CancellationToken cancellationToken) =>
            commands.ClearAsync(user.HouseholdId(), cancellationToken));

        var budget = api.MapGroup("/budget/{month}");

        budget.MapGet("/", (Month month, ClaimsPrincipal user, GetMonthBudget query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), month.FirstDay, cancellationToken));

        budget.MapPost("/assign", (Month month, EnvelopeAmount money, ClaimsPrincipal user, BudgetCommands commands, CancellationToken cancellationToken) =>
            commands.AssignAsync(user.HouseholdId(), money.EnvelopeId, month.FirstDay, money.Amount, cancellationToken));

        budget.MapPost("/assign-many", (Month month, EnvelopeAmounts money, ClaimsPrincipal user, BudgetCommands commands, CancellationToken cancellationToken) =>
            commands.AssignManyAsync(user.HouseholdId(), month.FirstDay, [.. money.Envelopes.OfType<EnvelopeAmount>().Select(each => (each.EnvelopeId, each.Amount))], cancellationToken));

        budget.MapPost("/same-as-last-month", (Month month, ClaimsPrincipal user, BudgetCommands commands, CancellationToken cancellationToken) =>
            commands.AssignSameAsLastMonthAsync(user.HouseholdId(), month.FirstDay, cancellationToken));

        budget.MapPost("/goals", (Month month, ClaimsPrincipal user, BudgetCommands commands, CancellationToken cancellationToken) =>
            commands.AssignToGoalsAsync(user.HouseholdId(), month.FirstDay, cancellationToken));

        budget.MapPost("/cover-overspending", (Month month, ClaimsPrincipal user, BudgetCommands commands, CancellationToken cancellationToken) =>
            commands.CoverOverspendingAsync(user.HouseholdId(), month.FirstDay, cancellationToken));

        budget.MapPost("/take-back", (Month month, EnvelopeAmount money, ClaimsPrincipal user, BudgetCommands commands, CancellationToken cancellationToken) =>
            commands.TakeBackAsync(user.HouseholdId(), money.EnvelopeId, month.FirstDay, money.Amount, cancellationToken));

        budget.MapPost("/move", (Month month, MoveAmount money, ClaimsPrincipal user, BudgetCommands commands, CancellationToken cancellationToken) =>
            commands.MoveAsync(user.HouseholdId(), money.FromEnvelopeId, money.ToEnvelopeId, month.FirstDay, money.Amount, cancellationToken));
    }

    internal sealed record EnvelopeAmount(Guid EnvelopeId, Money Amount);

    internal sealed record EnvelopeAmounts(IReadOnlyList<EnvelopeAmount?> Envelopes);

    internal sealed record MoveAmount(Guid FromEnvelopeId, Guid ToEnvelopeId, Money Amount);
}
