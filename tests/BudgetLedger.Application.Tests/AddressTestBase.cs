using BudgetLedger.Application.Addresses;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

/// <summary>
/// Asks for things by their address, at 8 AM on 1 March 2026 in Melbourne. The household has two accounts, a closed
/// one that is empty, and money for food and rent.
/// </summary>
public abstract class AddressTestBase
{
    protected static readonly Guid Everyday = Guid.NewGuid();
    protected static readonly Guid Savings = Guid.NewGuid();
    protected static readonly Guid OldBank = Guid.NewGuid();
    protected static readonly Guid Food = Guid.NewGuid();
    protected static readonly Guid Rent = Guid.NewGuid();
    protected static readonly Guid Unused = Guid.NewGuid();
    protected static readonly DateOnly March = new(2026, 3, 1);

    private static readonly Guid Household = Guid.NewGuid();

    private static readonly LedgerEvent[] Before =
    [
        new AccountOpened(Everyday, "Everyday", Money.FromDollars(1000m), new DateOnly(2026, 1, 1)),
        new AccountOpened(Savings, "Savings", Money.FromDollars(500m), new DateOnly(2026, 1, 1)),
        new AccountOpened(OldBank, "Old bank", Money.Zero, new DateOnly(2026, 1, 1)),
        new AccountClosed(OldBank),
        new EnvelopeCreated(Food, "Food"),
        new EnvelopeCreated(Rent, "Rent"),
        new EnvelopeCreated(Unused, "Unused"),
        new MoneyAssigned(Food, March, Money.FromDollars(100m)),
        new MoneyAssigned(Rent, March, Money.FromDollars(100m)),
    ];

    private readonly InMemoryLedgerStore _ledgers = new();
    private readonly AppAddresses _addresses;

    protected AddressTestBase()
    {
        _ledgers.Add(Household, Before);
        _addresses = new AppAddresses(
            _ledgers,
            new RecordedEntryReader(() => _ledgers.EventsOf(Household)),
            new FixedClock(new DateTimeOffset(2026, 2, 28, 21, 0, 0, TimeSpan.Zero)));
    }

    /// <summary>What was saved since the test began.</summary>
    protected IEnumerable<LedgerEvent> NewEvents => _ledgers.EventsOf(Household).Skip(Before.Length);

    /// <summary>Asks for one thing.</summary>
    /// <param name="address">The method and the path, such as "POST accounts/{id:guid}/close".</param>
    /// <param name="body">What to send along, or null for nothing.</param>
    /// <param name="named">What to put in place of each name in the address.</param>
    protected Task<Reply> AskAsync(string address, object? body = null, params (string Name, object Value)[] named)
    {
        var found = _addresses.All.Single(each => $"{each.Method} {each.Path}".Equals(address, StringComparison.Ordinal));
        var values = named.ToDictionary(each => each.Name, each => $"{each.Value}", StringComparer.Ordinal);

        return found.Answer(new Asked(Household, name => values[name], values.GetValueOrDefault, CancellationToken.None), body);
    }

    /// <summary>Adds something. Returns its ID.</summary>
    /// <param name="address">The method and the path.</param>
    /// <param name="body">What to add.</param>
    protected async Task<Guid> AddAsync(string address, object body) => ((Created)(await AskAsync(address, body)).Value!).Id;
}
