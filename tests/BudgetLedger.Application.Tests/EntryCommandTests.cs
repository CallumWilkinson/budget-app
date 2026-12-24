using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.Entries;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

public sealed class EntryCommandTests : ApplicationTestBase
{
    private static readonly Money FiveDollars = Money.FromDollars(5m);

    [Fact]
    public async Task Given_AnAccount_When_IncomeIsRecorded_Then_ItIsSaved()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);

        // When
        var id = await Entries.RecordIncomeAsync(Household, account, FiveDollars, FirstOfMarch, "Pay", null, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(new IncomeRecorded(id, account, FiveDollars, FirstOfMarch, "Pay"));
    }

    [Fact]
    public async Task Given_AnEnvelope_When_SpendingIsRecorded_Then_ItIsSaved()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var envelope = await CreateEnvelopeAsync("Groceries");

        // When
        var id = await Entries.RecordSpendingAsync(Household, account, envelope, FiveDollars, FirstOfMarch, "Shop", null, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(new SpendingRecorded(id, account, envelope, FiveDollars, FirstOfMarch, "Shop"));
    }

    [Fact]
    public async Task Given_TwoEnvelopes_When_APurchaseIsSplit_Then_EachPaysItsPartOfTheSamePurchase()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var food = await CreateEnvelopeAsync("Food");
        var home = await CreateEnvelopeAsync("Home");

        // When
        await Entries.SplitSpendingAsync(Household, account, FirstOfMarch, "Shop", [new(food, new Money(30_00)), new(home, new Money(12_50))], CancellationToken.None);

        // Then
        SavedEvents.OfType<SpendingRecorded>().Select(part => (part.EnvelopeId, part.Amount, part.Description, IsSplit: part.SplitId is not null)).Should().Equal(
            (food, new Money(30_00), "Shop", true),
            (home, new Money(12_50), "Shop", true));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(21)]
    public async Task Given_AnImpossibleNumberOfParts_When_APurchaseIsSplit_Then_ItIsRefused(int parts)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var food = await CreateEnvelopeAsync("Food");

        // When
        var split = () => Entries.SplitSpendingAsync(Household, account, FirstOfMarch, "Shop", Enumerable.Repeat(new SplitPart(food, FiveDollars), parts).ToList(), CancellationToken.None);

        // Then
        await split.Should().ThrowAsync<RefusedException>().WithMessage("Split it between 2 and 20 envelopes.");
    }

    [Fact]
    public async Task Given_APartOfASplitPurchase_When_ItIsFixed_Then_ItStaysPartOfIt()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var food = await CreateEnvelopeAsync("Food");
        await Entries.SplitSpendingAsync(Household, account, FirstOfMarch, "Shop", [new(food, FiveDollars), new(food, FiveDollars)], CancellationToken.None);
        var part = SavedEvents.OfType<SpendingRecorded>().First();

        // When
        var id = await Entries.RecordSpendingAsync(Household, account, food, new Money(7_00), FirstOfMarch, "Shop", part.EntryId, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(part with { EntryId = id, Amount = new Money(7_00) });
    }

    [Fact]
    public async Task Given_AnEnvelope_When_ARefundIsRecorded_Then_ItIsSaved()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var envelope = await CreateEnvelopeAsync("Groceries");

        // When
        var id = await Entries.RecordRefundAsync(Household, account, envelope, FiveDollars, FirstOfMarch, "Milk", null, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(new RefundRecorded(id, account, envelope, FiveDollars, FirstOfMarch, "Milk"));
    }

    [Fact]
    public async Task Given_TwoAccounts_When_ATransferIsRecorded_Then_ItIsSaved()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);

        // When
        var id = await Entries.RecordTransferAsync(Household, everyday, savings, FiveDollars, FirstOfMarch, "Save", null, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(new TransferRecorded(id, everyday, savings, FiveDollars, FirstOfMarch, "Save"));
    }

    [Fact]
    public async Task Given_AnEntry_When_Undone_Then_ThatIsSaved()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var id = await Entries.RecordIncomeAsync(Household, account, FiveDollars, FirstOfMarch, "Pay", null, CancellationToken.None);

        // When
        await Entries.UndoAsync(Household, id, CancellationToken.None);

        // Then
        SavedEvents[^1].Should().Be(new EntryUndone(id));
    }

    [Fact]
    public async Task Given_AWrongEntry_When_ItIsReplaced_Then_OnlyTheRightOneCounts()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var wrong = await Entries.RecordIncomeAsync(Household, account, Money.FromDollars(50m), FirstOfMarch, "Pay", null, CancellationToken.None);

        // When
        await Entries.RecordIncomeAsync(Household, account, FiveDollars, FirstOfMarch, "Pay", replaces: wrong, CancellationToken.None);

        // Then
        (await ListAccountsAsync()).Should().Equal(new AccountSummary(account, "Everyday", OpeningDay, FiveDollars));
    }

    [Fact]
    public async Task Given_RenamedAndClosedPlaces_When_EntriesAreListed_Then_TheyShowTodaysNames()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var envelope = await CreateEnvelopeAsync("Groceries");
        await Envelopes.RenameAsync(Household, envelope, "Food", CancellationToken.None);
        await Accounts.CloseAsync(Household, savings, CancellationToken.None);
        var transfer = new Entry(Guid.NewGuid(), Household, EntryKind.Transfer, February, FiveDollars, "Save", everyday, ToAccountId: savings);
        var spending = new Entry(Guid.NewGuid(), Household, EntryKind.Spending, February, FiveDollars, "Shop", everyday, EnvelopeId: envelope);

        // When
        var entries = await ListEntriesAsync(transfer, spending);

        // Then
        entries.Should().Equal(
            new EntrySummary(transfer.Id, EntryKind.Transfer, February, FiveDollars, "Save", "Everyday", "Savings", null, everyday, savings, null),
            new EntrySummary(spending.Id, EntryKind.Spending, February, FiveDollars, "Shop", "Everyday", null, "Food", everyday, null, envelope));
    }

    [Fact]
    public async Task Given_ABudgetClearedAfterItsEntriesWereRead_When_TheyAreListed_Then_NoneShow()
    {
        // Given
        var spending = new Entry(Guid.NewGuid(), Household, EntryKind.Spending, February, FiveDollars, "Shop", Guid.NewGuid(), EnvelopeId: Guid.NewGuid());

        // When
        var entries = await ListEntriesAsync(spending);

        // Then
        entries.Should().BeEmpty();
    }
}
