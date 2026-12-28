using System.Security.Claims;
using BudgetLedger.Application.BankImports;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Api.Endpoints;

public static class ImportEndpoints
{
    public static void MapImportEndpoints(this IEndpointRouteBuilder api)
    {
        var import = api.MapGroup("/accounts/{accountId:guid}/import");

        import.MapPost("/preview", (Guid accountId, BankCsv file, ClaimsPrincipal user, PreviewImport query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), accountId, file.Csv, file.MoneyOutIsPlus, cancellationToken));

        import.MapPost("/", (Guid accountId, ChosenRows chosen, ClaimsPrincipal user, ImportCommand command, CancellationToken cancellationToken) =>
            command.ExecuteAsync(user.HouseholdId(), accountId, [.. chosen.Rows.OfType<ImportRow>()], cancellationToken));
    }
}
