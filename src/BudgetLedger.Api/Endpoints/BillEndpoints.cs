using System.Security.Claims;
using System.Text;
using BudgetLedger.Application.Bills;
using BudgetLedger.Domain;

namespace BudgetLedger.Api.Endpoints;

public static class BillEndpoints
{
    public static void MapBillEndpoints(this IEndpointRouteBuilder api)
    {
        var bills = api.MapGroup("/bills");

        bills.MapGet("/", (ClaimsPrincipal user, ListBills query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), cancellationToken));

        bills.MapGet("/ahead", (ClaimsPrincipal user, LookAhead query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), cancellationToken));

        bills.MapGet("/regular", (ClaimsPrincipal user, FindRegularPayments query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), cancellationToken));

        bills.MapGet("/calendar.ics", async (ClaimsPrincipal user, BillCalendar query, CancellationToken cancellationToken) =>
            Results.Text(await query.ExecuteAsync(user.HouseholdId(), cancellationToken), "text/calendar", Encoding.UTF8));

        bills.MapPost("/", async (NewBill bill, ClaimsPrincipal user, BillCommands commands, CancellationToken cancellationToken) =>
            new Created(await commands.AddAsync(user.HouseholdId(), bill.Name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, bill.ToAccountId, cancellationToken)));

        bills.MapPut("/{id:guid}", (Guid id, ChangedBill bill, ClaimsPrincipal user, BillCommands commands, CancellationToken cancellationToken) =>
            commands.ChangeAsync(user.HouseholdId(), new Bill(id, bill.Name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, ToAccountId: bill.ToAccountId), bill.Due, cancellationToken));

        bills.MapPost("/{id:guid}/pay", (Guid id, Payment payment, ClaimsPrincipal user, BillCommands commands, CancellationToken cancellationToken) =>
            commands.PayAsync(user.HouseholdId(), id, payment.Due, payment.Amount, payment.PaidOn, cancellationToken));

        bills.MapPost("/{id:guid}/skip", (Guid id, Skipped skipped, ClaimsPrincipal user, BillCommands commands, CancellationToken cancellationToken) =>
            commands.SkipAsync(user.HouseholdId(), id, skipped.Due, cancellationToken));

        bills.MapPost("/{id:guid}/stop", (Guid id, ClaimsPrincipal user, BillCommands commands, CancellationToken cancellationToken) =>
            commands.StopAsync(user.HouseholdId(), id, cancellationToken));
    }

    internal sealed record NewBill(string Name, Guid AccountId, Guid? EnvelopeId, Money Amount, DateOnly FirstDue, BillFrequency Every, Guid? ToAccountId);

    internal sealed record ChangedBill(DateOnly Due, string Name, Guid AccountId, Guid? EnvelopeId, Money Amount, DateOnly FirstDue, BillFrequency Every, Guid? ToAccountId);

    internal sealed record Payment(DateOnly Due, Money Amount, DateOnly PaidOn);

    internal sealed record Skipped(DateOnly Due);
}
