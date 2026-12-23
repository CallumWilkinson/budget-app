using BudgetLedger.Application.Entries;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

public sealed class ExportTests : ApplicationTestBase
{
    private const string _headings = "Date,Kind,Amount,Description,Account,To account,Envelope";

    [Fact]
    public async Task Given_EachKindOfEntry_When_Exported_Then_EachIsALineWithNamesAndSigns()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var food = await CreateEnvelopeAsync("Food");
        var pay = NewEntry(EntryKind.Income, 1200_05, "Pay", everyday);
        var shop = NewEntry(EntryKind.Spending, 45_50, "Aldi, Fitzroy", everyday) with { EnvelopeId = food };
        var save = NewEntry(EntryKind.Transfer, 10_00, "", everyday) with { ToAccountId = savings };
        var correction = NewEntry(EntryKind.Correction, -7, "", everyday);

        // When
        var csv = await ExportAsync(pay, shop, save, correction);

        // Then
        csv.Split("\r\n").Should().Equal(
            _headings,
            "2026-02-01,Income,1200.05,\"Pay\",\"Everyday\",\"\",\"\"",
            "2026-02-01,Spending,-45.50,\"Aldi, Fitzroy\",\"Everyday\",\"\",\"Food\"",
            "2026-02-01,Transfer,10.00,\"\",\"Everyday\",\"Savings\",\"\"",
            "2026-02-01,Correction,-0.07,\"\",\"Everyday\",\"\",\"\"");
    }

    [Theory]
    [InlineData("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")]
    [InlineData("+1", "\"'+1\"")]
    [InlineData("-1", "\"'-1\"")]
    [InlineData("@SUM(1)", "\"'@SUM(1)\"")]
    [InlineData("1+1=2", "\"1+1=2\"")]
    public async Task Given_ADescriptionThatLooksLikeAFormula_When_Exported_Then_ASpreadsheetKeepsItAsText(string description, string expected)
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var entry = NewEntry(EntryKind.Income, 1_00, description, everyday);

        // When
        var csv = await ExportAsync(entry);

        // Then
        csv.Split("\r\n")[1].Should().Be($"2026-02-01,Income,1.00,{expected},\"Everyday\",\"\",\"\"");
    }

    private static Entry NewEntry(EntryKind kind, long cents, string description, Guid accountId) =>
        new(Guid.NewGuid(), Household, kind, February, new Money(cents), description, accountId);
}
