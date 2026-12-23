using BudgetLedger.Application.Entries;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

public sealed class FindTests : ApplicationTestBase
{
    [Theory]
    [InlineData("woolies", new[] { "Woolies Fitzroy" })]
    [InlineData(" FITZROY ", new[] { "Woolies Fitzroy" })]
    [InlineData("everyday", new[] { "Woolies Fitzroy", "Top up" })]
    [InlineData("saving", new[] { "Top up" })]
    [InlineData("food", new[] { "Woolies Fitzroy" })]
    [InlineData("1234.5", new[] { "Woolies Fitzroy" })]
    [InlineData("$1234.50", new[] { "Woolies Fitzroy" })]
    [InlineData("-$1,234.50", new[] { "Woolies Fitzroy" })]
    [InlineData("-$", new[] { "Woolies Fitzroy" })]
    [InlineData("yacht", new string[0])]
    public async Task Given_SpendingAndATransfer_When_SomeTextIsLookedFor_Then_EntriesWithItAreFound(string text, string[] expected)
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var food = await CreateEnvelopeAsync("Food");
        var shop = new Entry(Guid.NewGuid(), Household, EntryKind.Spending, February, new Money(1234_50), "Woolies Fitzroy", everyday, EnvelopeId: food);
        var topUp = new Entry(Guid.NewGuid(), Household, EntryKind.Transfer, OpeningDay, new Money(10_00), "Top up", everyday, savings);

        // When
        var found = await FindEntriesAsync(text, shop, topUp);

        // Then
        found.Select(entry => entry.Description).Should().Equal(expected);
    }

    [Fact]
    public async Task Given_ACorrectionThatLoweredABalance_When_ItsAmountIsLookedFor_Then_ItIsFound()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var correction = new Entry(Guid.NewGuid(), Household, EntryKind.Correction, February, new Money(-7_25), "", everyday);

        // When
        var found = await FindEntriesAsync("-$7.25", correction);

        // Then
        found.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_MoreThanAHundredEntriesWithTheText_When_LookedFor_Then_OnlyAHundredAreFound()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var coffees = Enumerable.Range(1, 101).Select(_ => new Entry(Guid.NewGuid(), Household, EntryKind.Income, February, new Money(5_00), "Coffee", everyday));

        // When
        var found = await FindEntriesAsync("coffee", [.. coffees]);

        // Then
        found.Should().HaveCount(100);
    }
}
