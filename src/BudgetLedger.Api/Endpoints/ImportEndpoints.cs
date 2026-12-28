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

        api.MapPost("/bank-file", (FileToSort file, ClaimsPrincipal user, SortBankFile command, CancellationToken cancellationToken) =>
            command.ExecuteAsync(user.HouseholdId(), file.AccountId, file.Csv, file.MoneyOutIsPlus, cancellationToken));

        api.MapGet("/shops", (ClaimsPrincipal user, ListShops query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), cancellationToken));

        api.MapPut("/shops", (SortedShop shop, ClaimsPrincipal user, MoveShop command, CancellationToken cancellationToken) =>
            command.ExecuteAsync(user.HouseholdId(), shop.Shop, shop.Category, cancellationToken));
    }
}
