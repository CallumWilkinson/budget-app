using System.Security.Claims;
using BudgetLedger.Application;
using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.PutAway;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Api.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder api)
    {
        var accounts = api.MapGroup("/accounts");

        accounts.MapGet("/", (ClaimsPrincipal user, ListAccounts query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), cancellationToken));

        accounts.MapPost("/", async (NewAccount account, ClaimsPrincipal user, AccountCommands commands, CancellationToken cancellationToken) =>
            new Created(await commands.OpenAsync(user.HouseholdId(), account.Name, account.OpeningBalance, account.OpenedOn, cancellationToken)));

        accounts.MapPut("/{id:guid}/name", (Guid id, Named renamed, ClaimsPrincipal user, AccountCommands commands, CancellationToken cancellationToken) =>
            commands.RenameAsync(user.HouseholdId(), id, renamed.Name, cancellationToken));

        accounts.MapPut("/{id:guid}/balance", (Guid id, ActualBalance actual, ClaimsPrincipal user, AccountCommands commands, CancellationToken cancellationToken) =>
            commands.CorrectBalanceAsync(user.HouseholdId(), id, actual.Balance, cancellationToken));

        accounts.MapPost("/{id:guid}/start", (Guid id, StartingBalance start, ClaimsPrincipal user, AccountCommands commands, CancellationToken cancellationToken) =>
            commands.StartFromAsync(user.HouseholdId(), id, start.Balance, start.LastDay, cancellationToken));

        accounts.MapPost("/{id:guid}/close", (Guid id, ClaimsPrincipal user, AccountCommands commands, CancellationToken cancellationToken) =>
            commands.CloseAsync(user.HouseholdId(), id, cancellationToken));

        accounts.MapPost("/{id:guid}/reopen", (Guid id, ClaimsPrincipal user, AccountCommands commands, CancellationToken cancellationToken) =>
            commands.ReopenAsync(user.HouseholdId(), id, cancellationToken));

        api.MapGet("/put-away", (ClaimsPrincipal user, ListPutAway query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), cancellationToken));
    }
}
