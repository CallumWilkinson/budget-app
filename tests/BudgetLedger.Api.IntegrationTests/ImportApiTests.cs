using System.Net;
using System.Net.Http.Json;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class ImportApiTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    private const string _csv = "Date,Amount,Description\n05/01/2026,-12.50,Aldi\n06/01/2026,2000.00,Pay";
    private const string _shops = "05/01/2026,-12.50,ALDI 45\n06/01/2026,2000.00,Pay\n07/01/2026,-7.00,ZYXW 12\n08/01/2026,-8.00,ALDI 46";

    [Fact]
    public async Task Given_APurchaseSplitBetweenEnvelopes_When_TheBanksFileIsRead_Then_ItsLineIsAlreadyThere()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var food = await CreateEnvelopeAsync(browser, "Food");
        var home = await CreateEnvelopeAsync(browser, "Home");
        await DoAsync(browser, "entries/split", new { accountId = everyday, date = "2026-01-10", description = "Shop", parts = new[] { new { envelopeId = food, amount = 30_00 }, new { envelopeId = home, amount = 12_50 } } });

        // When
        var rows = await PreviewAsync(browser, everyday, "10/01/2026,-42.50,SHOP");

        // Then
        rows.Select(row => row.Status).Should().Equal("AlreadyThere");
    }

    [Fact]
    public async Task Given_ABankFile_When_PreviewedAndImported_Then_ItsLinesAreInTheActivity()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var groceries = await CreateEnvelopeAsync(browser, "Groceries");

        // When
        var preview = await PreviewAsync(browser, everyday, _csv);
        await DoAsync(browser, $"accounts/{everyday}/import", new { rows = new[] { preview[0] with { EnvelopeId = groceries }, preview[1] } });

        // Then
        (await GetAsync<EntryRow[]>(browser, "entries/2026-01")).Should().Equal(
            new EntryRow("Income", new DateOnly(2026, 1, 6), 2000_00, "Pay", "Everyday", null, null),
            new EntryRow("Spending", new DateOnly(2026, 1, 5), 12_50, "Aldi", "Everyday", null, "Groceries"));
    }

    [Fact]
    public async Task Given_ABill_When_TheLineThatPaidItIsImported_Then_ItIsDueAWeekLater()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var due = TodayInMelbourne();
        await AddAsync(browser, "bills", new { name = "Rent", accountId = everyday, envelopeId = await CreateEnvelopeAsync(browser, "Home"), toAccountId = (Guid?)null, amount = 50_00, firstDue = due, every = "Weekly" });

        // When
        var row = (await PreviewAsync(browser, everyday, $"{due:dd/MM/yyyy},-50.00,AGENT")).Single();
        await DoAsync(browser, $"accounts/{everyday}/import", new { rows = new[] { new { row.Id, row.Date, row.Amount, row.Description, bill = new { id = row.BillId, due } } } });

        // Then
        (await GetAsync<BillRow[]>(browser, "bills")).Single().Due.Should().Be(due.AddDays(7));
    }

    [Fact]
    public async Task Given_AnImportedFile_When_PreviewedAgain_Then_ItsLinesAreAlreadyThere()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var preview = await PreviewAsync(browser, everyday, "06/01/2026,+2000.00,Pay");
        await DoAsync(browser, $"accounts/{everyday}/import", new { rows = preview });

        // When
        var again = await PreviewAsync(browser, everyday, _csv);

        // Then
        again.Select(row => row.Status).Should().Equal("New", "AlreadyThere");
    }

    [Fact]
    public async Task Given_AnImport_When_SentTwiceAtOnce_Then_OnlyOneIsSaved()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);
        var rows = await PreviewAsync(browser, everyday, "06/01/2026,+2000.00,Pay");

        // When
        await Task.WhenAll(Enumerable.Range(1, 2).Select(_ => SendForStatusAsync(browser, $"accounts/{everyday}/import", new { rows })));

        // Then
        (await GetAsync<AccountRow[]>(browser, "accounts")).Should().Equal(new AccountRow("Everyday", 2100_00));
    }

    [Fact]
    public async Task Given_TwoHouseholds_When_BothImportARowWithTheSameId_Then_TheFirstKeepsItsEntry()
    {
        // Given
        using var first = await SignUpAsync();
        using var second = await SignUpAsync();
        var firstAccount = await OpenAccountAsync(first, "Everyday", 0);
        var secondAccount = await OpenAccountAsync(second, "Everyday", 0);
        var rows = await PreviewAsync(first, firstAccount, "06/01/2026,+2000.00,Pay");
        await DoAsync(first, $"accounts/{firstAccount}/import", new { rows });

        // When
        await DoAsync(second, $"accounts/{secondAccount}/import", new { rows });

        // Then
        (await GetAsync<EntryRow[]>(first, "entries/2026-01")).Should().Equal(
            new EntryRow("Income", new DateOnly(2026, 1, 6), 2000_00, "Pay", "Everyday", null, null));
    }

    [Fact]
    public async Task Given_AnEmptyRow_When_Imported_Then_ItIsIgnored()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);

        // When
        var status = await SendForStatusAsync(browser, $"accounts/{everyday}/import", new { rows = new object?[] { null } });

        // Then
        status.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Given_ACardFileThatShowsMoneyOutWithoutAMinus_When_PreviewedThatWay_Then_SpendingIsMoneyOut()
    {
        // Given
        using var browser = await SignUpAsync();
        var card = await OpenAccountAsync(browser, "Card", 0);

        // When
        var preview = await PreviewAsync(browser, card, "05/01/2026,12.50,Aldi", moneyOutIsPlus: true);

        // Then
        preview.Select(row => row.Amount).Should().Equal(-12_50);
    }

    [Fact]
    public async Task Given_AFileThatIsNotFromABank_When_Previewed_Then_TheReasonIsGiven()
    {
        // Given
        using var browser = await SignUpAsync();
        var everyday = await OpenAccountAsync(browser, "Everyday", 100_00);

        // When
        var answer = await SendForAnswerAsync(browser, $"accounts/{everyday}/import/preview", new { csv = "Dear diary" });

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.UnprocessableEntity, "That doesn't look like a bank's CSV file. It needs a date, an amount and a description."));
    }

    [Fact]
    public async Task Given_ANewHousehold_When_ABankFileIsSorted_Then_ItSaysHowManyLinesAreNew()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        using var response = await SendAsync(browser, "bank-file", new { csv = _shops });

        // Then
        (await ReadAsync<SortedRow>(response)).Should().Be(new SortedRow(Added: 4, AlreadyThere: 0, TooEarly: 0, new DateOnly(2026, 1, 8)));
    }

    [Fact]
    public async Task Given_ACardFileThatShowsMoneyOutWithoutAMinus_When_ItIsSortedThatWay_Then_ItIsSpending()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        await DoAsync(browser, "bank-file", new { csv = "05/01/2026,12.50,ALDI 45", moneyOutIsPlus = true });

        // Then
        (await GetAsync<ShopRows>(browser, "shops")).Shops.Should().Equal(new ShopRow("ALDI", "Groceries", 1, 12_50));
    }

    [Fact]
    public async Task Given_ASortedBankFile_When_TheShopsAreListed_Then_EachHasItsCategoryAndWhatWasSpent()
    {
        // Given
        using var browser = await SignUpAsync();
        await DoAsync(browser, "bank-file", new { csv = _shops });

        // When
        var list = await GetAsync<ShopRows>(browser, "shops");

        // Then
        list.Shops.Should().Equal(
            new ShopRow("ZYXW", "Not sorted yet", 1, 7_00),
            new ShopRow("ALDI", "Groceries", 2, 20_50));
    }

    [Fact]
    public async Task Given_AShopThatIsNotSorted_When_ItIsPutInACategory_Then_ItsSpendingMovesThere()
    {
        // Given
        using var browser = await SignUpAsync();
        await DoAsync(browser, "bank-file", new { csv = _shops });

        // When
        using var response = await browser.PutAsJsonAsync(new Uri("/api/shops", UriKind.Relative), new { shop = "ZYXW", category = "Pets" });

        // Then
        (await GetAsync<ShopRows>(browser, "shops")).Shops.Should().Equal(
            new ShopRow("ALDI", "Groceries", 2, 20_50),
            new ShopRow("ZYXW", "Pets", 1, 7_00));
    }

    private static async Task<ImportRow[]> PreviewAsync(HttpClient browser, Guid account, string csv, bool moneyOutIsPlus = false)
    {
        using var response = await SendAsync(browser, $"accounts/{account}/import/preview", new { csv, moneyOutIsPlus });

        return await ReadAsync<ImportRow[]>(response);
    }

    private sealed record SortedRow(int Added, int AlreadyThere, int TooEarly, DateOnly LastDay);

    private sealed record ShopRows(IReadOnlyList<ShopRow> Shops);
}
