using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Query: every shop a household spent money at, so that it can move one to another envelope.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class ListShops(IEntryReader entries, ILedgerStore ledgers)
{
    public async Task<ShopList> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        // The entries first, so that the ledger has every envelope they are in.
        var recorded = await entries.ListAsync(householdId, DateOnly.MinValue, DateOnly.MaxValue, cancellationToken);
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        var canMove = MoveShop.CanMove(ledger);
        var names = ledger.Envelopes.ToDictionary(envelope => envelope.Id, envelope => envelope.Name);

        var shops = recorded
            .Where(entry => entry.EnvelopeId is not null)
            .GroupBy(entry => Shop.Of(entry.Description).Name, StringComparer.Ordinal)
            .Select(visits => new ShopSpending(visits.Key, names[visits.OrderByDescending(canMove).First().EnvelopeId!.Value], visits.Count(), Total(visits)))
            .OrderByDescending(shop => shop.Category.Equals(Shop.NotSorted.Name, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(shop => shop.Spent.Cents)
            .ToList();

        var categories = ledger.Envelopes.Where(envelope => !envelope.IsArchived).Select(envelope => envelope.Name)
            .Concat(Shop.Categories.Select(category => category.Name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ShopList(shops, categories);
    }

    private static Money Total(IEnumerable<Entry> visits) =>
        visits.Aggregate(Money.Zero, (total, entry) => entry.Kind is EntryKind.Refund ? total - entry.Amount : total + entry.Amount);
}
