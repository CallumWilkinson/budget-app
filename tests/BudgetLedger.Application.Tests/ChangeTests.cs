using BudgetLedger.Application.LookingBack;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

public sealed class ChangeTests : ApplicationTestBase
{
    private static readonly Guid Everyday = Guid.NewGuid();
    private static readonly Guid Savings = Guid.NewGuid();
    private static readonly Guid Food = Guid.NewGuid();
    private static readonly Guid Fun = Guid.NewGuid();
    private static readonly Guid Rent = Guid.NewGuid();
    private static readonly Guid Shop = Guid.NewGuid();
    private static readonly Money TwentyDollars = new(20_00);

    private static readonly (LedgerEvent Happened, string Text)[] EveryChange =
    [
        (new ExampleStarted(), "Filled the budget with example money"),
        (new BudgetCleared(), "Cleared the example money"),
        (new AccountOpened(Everyday, "Everyday", new Money(1_234_50), OpeningDay), "Opened Everyday with $1,234.50"),
        (new AccountOpened(Savings, "Savings", Money.Zero, OpeningDay), "Opened Savings with $0.00"),
        (new AccountRenamed(Everyday, "Bank"), "Renamed Everyday to Bank"),
        (new AccountClosed(Savings), "Closed Savings"),
        (new AccountReopened(Savings), "Reopened Savings"),
        (new EnvelopeCreated(Food, "Food"), "Created the envelope Food"),
        (new EnvelopeCreated(Fun, "Fun"), "Created the envelope Fun"),
        (new EnvelopeRenamed(Food, "Groceries"), "Renamed Food to Groceries"),
        (new EnvelopeArchived(Fun), "Archived Fun"),
        (new EnvelopeRestored(Fun), "Brought back Fun"),
        (new EnvelopeGrouped(Fun, "Treats"), "Put Fun in the group Treats"),
        (new EnvelopeNoted(Fun, "Cinema on Tuesdays"), "Wrote a note on Fun: Cinema on Tuesdays"),
        (new EnvelopeNoted(Fun, ""), "Removed the note on Fun"),
        (new EnvelopePinned(Fun, true), "Pinned Fun to the top"),
        (new EnvelopePinned(Fun, false), "Unpinned Fun"),
        (new EnvelopeGrouped(Fun, ""), "Took Fun out of its group"),
        (new EnvelopeGoalSet(Fun, TwentyDollars), "Set a goal for Fun: $20.00 every month"),
        (new EnvelopeGoalSet(Fun, TwentyDollars, February), "Set a goal for Fun: $20.00 by the end of February 2026"),
        (new EnvelopeGoalSet(Fun, Money.Zero), "Removed the goal of Fun"),
        (new MoneyAssigned(Food, February, TwentyDollars), "Put $20.00 in Groceries for February 2026"),
        (new MoneyTakenBack(Food, February, TwentyDollars), "Took $20.00 out of Groceries for February 2026"),
        (new MoneyMoved(Food, Fun, February, TwentyDollars), "Moved $20.00 from Groceries to Fun for February 2026"),
        (new IncomeRecorded(Guid.NewGuid(), Everyday, TwentyDollars, February, "Pay"), "Income of $20.00 into Bank on 1 February 2026 (Pay)"),
        (new SpendingRecorded(Shop, Everyday, Food, TwentyDollars, February, ""), "Spent $20.00 from Groceries on 1 February 2026"),
        (new EntryUndone(Shop), "Undone: Spent $20.00 from Groceries on 1 February 2026"),
        (new RefundRecorded(Guid.NewGuid(), Everyday, Food, TwentyDollars, February, "Milk"), "Refund of $20.00 to Groceries on 1 February 2026 (Milk)"),
        (new TransferRecorded(Guid.NewGuid(), Everyday, Savings, TwentyDollars, February, ""), "Transferred $20.00 from Bank to Savings on 1 February 2026"),
        (new BalanceCorrected(Guid.NewGuid(), Everyday, new Money(-15_00), February), "Corrected Bank by -$15.00 to match the bank"),
        (new BillAdded(Rent, "Rent", Everyday, Food, TwentyDollars, February, BillFrequency.Weekly), "Added the bill Rent of $20.00"),
        (new BillChanged(Rent, "Home", Everyday, Food, TwentyDollars, February, BillFrequency.Weekly), "Changed the bill Rent: now the bill Home of $20.00"),
        (new BillPaid(Rent, Shop, TwentyDollars), "Recorded the bill Home"),
        (new BillSkipped(Rent), "Skipped the bill Home once"),
        (new BillStopped(Rent), "Stopped the bill Home"),
        (new BillAdded(Rent, "Pay", Everyday, null, TwentyDollars, February, BillFrequency.Weekly), "Added the regular income Pay of $20.00"),
        (new BillAdded(Rent, "Save", Everyday, null, TwentyDollars, February, BillFrequency.Weekly, Savings), "Added the regular transfer Save of $20.00"),
    ];

    [Fact]
    public async Task Given_EverythingThatCanHappen_When_Listed_Then_EachIsInPlainEnglishWithTheNamesOfThatTime()
    {
        // Given
        var history = EveryChange.Select(change => change.Happened).ToList();

        // When
        var changes = await ListChangesAsync(history);

        // Then
        changes.Reverse().Select(change => change.Text).Should().Equal(EveryChange.Select(change => change.Text));
    }

    [Fact]
    public void Given_TheEventsOfTheDomain_When_ComparedWithThisTest_Then_NoneIsForgotten()
    {
        // Given
        var events = typeof(LedgerEvent).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(LedgerEvent)));

        // When
        var tested = EveryChange.Select(change => change.Happened.GetType()).Distinct();

        // Then
        tested.Should().BeEquivalentTo(events);
    }

    [Fact]
    public async Task Given_MoreChangesThanFit_When_Listed_Then_TheNewestAreFirstAndTheOldestAreLeftOut()
    {
        // Given
        var history = Enumerable.Range(1, 201).Select(number => new EnvelopeCreated(Guid.NewGuid(), $"Number {number}")).ToList();

        // When
        var changes = await ListChangesAsync(history);

        // Then
        new[] { changes[0], changes[^1] }.Should().Equal(
            new Change(201, DateTimeOffset.UnixEpoch.AddHours(3).AddMinutes(20), "Created the envelope Number 201", "Sam"),
            new Change(2, DateTimeOffset.UnixEpoch.AddMinutes(1), "Created the envelope Number 2", "Sam"));
    }
}
