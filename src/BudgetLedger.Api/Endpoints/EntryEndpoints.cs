using System.Security.Claims;
using System.Text;
using BudgetLedger.Application.Entries;
using BudgetLedger.Domain;

namespace BudgetLedger.Api.Endpoints;

public static class EntryEndpoints
{
    public static void MapEntryEndpoints(this IEndpointRouteBuilder api)
    {
        var entries = api.MapGroup("/entries");

        entries.MapGet("/{month}", (Month month, ClaimsPrincipal user, ListEntries query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), month.FirstDay, month.FirstDay.AddMonths(1).AddDays(-1), cancellationToken));

        entries.MapGet("/find", (string text, ClaimsPrincipal user, FindEntries query, CancellationToken cancellationToken) =>
            query.ExecuteAsync(user.HouseholdId(), text, cancellationToken));

        entries.MapGet("/export", async (ClaimsPrincipal user, ExportEntries query, CancellationToken cancellationToken) =>
            // Excel only reads accents correctly when the file starts with a byte order mark.
            Results.File(Encoding.UTF8.GetBytes($"\uFEFF{await query.ExecuteAsync(user.HouseholdId(), cancellationToken)}"), "text/csv", "budget.csv"));

        entries.MapPost("/income", async (NewIncome entry, ClaimsPrincipal user, EntryCommands commands, CancellationToken cancellationToken) =>
            new Created(await commands.RecordIncomeAsync(user.HouseholdId(), entry.AccountId, entry.Amount, entry.Date, entry.Description, entry.Replaces, cancellationToken)));

        entries.MapPost("/spending", async (NewSpending entry, ClaimsPrincipal user, EntryCommands commands, CancellationToken cancellationToken) =>
            new Created(await commands.RecordSpendingAsync(user.HouseholdId(), entry.AccountId, entry.EnvelopeId, entry.Amount, entry.Date, entry.Description, entry.Replaces, cancellationToken)));

        entries.MapPost("/split", (SplitPurchase purchase, ClaimsPrincipal user, EntryCommands commands, CancellationToken cancellationToken) =>
            commands.SplitSpendingAsync(user.HouseholdId(), purchase.AccountId, purchase.Date, purchase.Description, [.. purchase.Parts.OfType<SplitPart>()], cancellationToken));

        entries.MapPost("/refund", async (NewSpending entry, ClaimsPrincipal user, EntryCommands commands, CancellationToken cancellationToken) =>
            new Created(await commands.RecordRefundAsync(user.HouseholdId(), entry.AccountId, entry.EnvelopeId, entry.Amount, entry.Date, entry.Description, entry.Replaces, cancellationToken)));

        entries.MapPost("/transfer", async (NewTransfer entry, ClaimsPrincipal user, EntryCommands commands, CancellationToken cancellationToken) =>
            new Created(await commands.RecordTransferAsync(user.HouseholdId(), entry.FromAccountId, entry.ToAccountId, entry.Amount, entry.Date, entry.Description, entry.Replaces, cancellationToken)));

        entries.MapPost("/{id:guid}/undo", (Guid id, ClaimsPrincipal user, EntryCommands commands, CancellationToken cancellationToken) =>
            commands.UndoAsync(user.HouseholdId(), id, cancellationToken));
    }

    internal sealed record NewIncome(Guid AccountId, Money Amount, DateOnly Date, string Description, Guid? Replaces = null);

    internal sealed record NewSpending(Guid AccountId, Guid EnvelopeId, Money Amount, DateOnly Date, string Description, Guid? Replaces = null);

    internal sealed record SplitPurchase(Guid AccountId, DateOnly Date, string Description, IReadOnlyList<SplitPart?> Parts);

    internal sealed record NewTransfer(Guid FromAccountId, Guid ToAccountId, Money Amount, DateOnly Date, string Description, Guid? Replaces = null);
}
