using BudgetLedger.Application.BankImports;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

/// <summary>
/// From a bank's file to spending by category, with nothing to set up.
/// </summary>
public sealed class BankFileFirstTests : ApplicationTestBase
{
    [Fact]
    public async Task Given_NothingSetUp_When_AFileIsDroppedIn_Then_SpendingIsSortedByCategory()
    {
        // Given
        const string File = """
            02/02/2026,-80.00,WOOLWORTHS 3187 RICHMOND VIC AU Card xx1234 Value Date: 01/02/2026
            03/02/2026,-20.00,EFTPOS PURCHASE ALDI STORES 45 RICHMOND
            04/02/2026,-15.50,SQ *THE CORNER CAFE Richmond
            05/02/2026,-9.00,ZYXW HOLDINGS
            06/02/2026,+2000.00,SALARY ACME
            """;

        // When
        await SortFileAsync(File);

        // Then
        (await ListSpendingAsync()).Should().BeEquivalentTo(new Dictionary<string, Money>(StringComparer.Ordinal)
        {
            ["Groceries"] = Money.FromDollars(100m),
            ["Eating out"] = Money.FromDollars(15.50m),
            ["Not sorted yet"] = Money.FromDollars(9m),
        });
    }

    [Theory]
    [InlineData("V4321 01/12 WOOLWORTHS 3187 RICHMOND 74564726001", "WOOLWORTHS", "Groceries")]
    [InlineData("VISA DEBIT PURCHASE CARD 1234 COLES 0456 HAWTHORN", "COLES", "Groceries")]
    [InlineData("COLES EXPRESS 1789 HAWTHORN", "COLES EXPRESS", "Transport")]
    [InlineData("UBER *TRIP HELP.UBER.COM", "UBER", "Transport")]
    [InlineData("UBER *EATS HELP.UBER.COM", "UBER EATS", "Eating out")]
    [InlineData("7-ELEVEN 2134 CARLTON", "7 ELEVEN", "Transport")]
    [InlineData("McDonald's Fitzroy", "MCDONALDS", "Eating out")]
    [InlineData("DOMINO’S 98765", "DOMINOS", "Eating out")]
    [InlineData("PAYPAL *SPOTIFY 4029357733", "SPOTIFY", "Fun and subscriptions")]
    [InlineData("DIRECT DEBIT 123456 AGL SALES PTY LTD", "AGL", "Power, gas and water")]
    [InlineData("APPLE.COM/BILL SYDNEY", "APPLE COM BILL", "Fun and subscriptions")]
    [InlineData("SQ *THE CORNER CAFE 12 SMITH ST", "THE CORNER CAFE", "Eating out")]
    [InlineData("Transfer to xx1234 Stan", "TRANSFER TO", "Transfers")]
    [InlineData("Smith Real Estate 0042", "SMITH REAL ESTATE", "Rent or mortgage")]
    [InlineData("SHELLEY'S FLOWERS", "SHELLEYS FLOWERS", "Not sorted yet")]
    [InlineData("VISA PURCHASE 1234", "VISA PURCHASE 1234", "Not sorted yet")]
    public async Task Given_WhatABankWrites_When_ItIsSorted_Then_TheShopAndItsCategoryAreFound(string description, string shop, string category)
    {
        // Given
        var file = $"01/02/2026,-10.00,{description}";

        // When
        await SortFileAsync(file);

        // Then
        (await ListShopsAsync()).Shops.Should().Equal(new ShopSpending(shop, category, 1, Money.FromDollars(10m)));
    }

    [Fact]
    public async Task Given_AShopInTheWrongPlace_When_ItIsMoved_Then_AllItsSpendingMoves()
    {
        // Given
        await SortFileAsync("01/02/2026,-10.00,ZYXW 12\n08/02/2026,-20.00,ZYXW 34\n09/02/2026,-5.00,OTHER");

        // When
        await MoveShopAsync("ZYXW", "Pets");

        // Then
        (await ListSpendingAsync()).Should().BeEquivalentTo(new Dictionary<string, Money>(StringComparer.Ordinal)
        {
            ["Pets"] = Money.FromDollars(30m),
            ["Not sorted yet"] = Money.FromDollars(5m),
        });
    }

    [Fact]
    public async Task Given_AShopThatWasMoved_When_TheNextFileHasIt_Then_ItGoesToTheSamePlace()
    {
        // Given
        await SortFileAsync("01/02/2026,-10.00,WOOLWORTHS 12");
        await MoveShopAsync("WOOLWORTHS", "Work lunches");

        // When
        await SortFileAsync("20/02/2026,-7.00,WOOLWORTHS 99 CITY");

        // Then
        (await ListSpendingAsync()).Should().BeEquivalentTo(new Dictionary<string, Money>(StringComparer.Ordinal) { ["Work lunches"] = Money.FromDollars(17m) });
    }

    [Fact]
    public async Task Given_AFileThatWasUsed_When_ALongerOneOverlaps_Then_OnlyTheNewLinesAreAdded()
    {
        // Given
        await SortFileAsync("01/02/2026,-5.00,COFFEE\n01/02/2026,-5.00,COFFEE\n02/02/2026,-9.00,ALDI");

        // When
        var sorted = await SortFileAsync("01/02/2026,-5.00,COFFEE\n01/02/2026,-5.00,COFFEE\n02/02/2026,-9.00,ALDI\n03/02/2026,-5.00,COFFEE");

        // Then
        sorted.Should().Be(new SortedFile(Added: 1, AlreadyThere: 3, TooEarly: 0, LastDay: new DateOnly(2026, 2, 3)));
    }

    [Fact]
    public async Task Given_ALineTheBankDatedAgain_When_TheNextFileHasItsNewDate_Then_ItIsNotCountedTwice()
    {
        // Given
        await SortFileAsync("01/02/2026,-5.00,COFFEE\n02/02/2026,-42.00,ALDI PENDING");

        // When
        var sorted = await SortFileAsync("01/02/2026,-5.00,COFFEE\n04/02/2026,-42.00,ALDI");

        // Then
        sorted.Should().Be(new SortedFile(Added: 0, AlreadyThere: 2, TooEarly: 0, LastDay: new DateOnly(2026, 2, 4)));
    }

    [Fact]
    public async Task Given_ACoffeeEveryDay_When_TheNextFileStartsADayLater_Then_ItsFirstCoffeeIsNew()
    {
        // Given
        await SortFileAsync("01/02/2026,-5.00,COFFEE\n02/02/2026,-5.00,COFFEE");

        // When
        var sorted = await SortFileAsync("03/02/2026,-5.00,COFFEE\n04/02/2026,-5.00,COFFEE");

        // Then
        sorted.Should().Be(new SortedFile(Added: 2, AlreadyThere: 0, TooEarly: 0, LastDay: new DateOnly(2026, 2, 4)));
    }

    [Fact]
    public async Task Given_ExampleMoney_When_ARealFileIsDroppedIn_Then_OnlyTheRealMoneyIsLeft()
    {
        // Given
        await AddExamplesAsync();

        // When
        await SortFileAsync("01/02/2026,-10.00,ALDI");

        // Then
        (await ListAccountsAsync()).Select(account => (account.Name, account.OpenedOn, account.Balance)).Should().Equal(("Everyday", February, Money.FromDollars(-10m)));
    }

    [Fact]
    public async Task Given_LinesFromBeforeTheAccount_When_TheFileIsDroppedIn_Then_TheyAreLeftOut()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);

        // When
        var sorted = await SortFileAsync("31/12/2025,-5.00,COFFEE\n01/01/2026,-5.00,COFFEE");

        // Then
        sorted.Should().Be(new SortedFile(Added: 1, AlreadyThere: 0, TooEarly: 1, LastDay: OpeningDay));
    }

    [Fact]
    public async Task Given_TwoAccounts_When_AFileIsDroppedIn_Then_ItAsksWhichOne()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        await OpenAccountAsync("Savings", 100m);

        // When
        var reason = await AttemptAsync(() => SortFileAsync("01/02/2026,-5.00,COFFEE"));

        // Then
        reason.Should().Be("Choose which account this file is for.");
    }

    [Fact]
    public async Task Given_TwoAccounts_When_OneIsChosen_Then_TheMoneyLeavesThatOne()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        var savings = await OpenAccountAsync("Savings", 100m);

        // When
        await SortFileAsync("01/02/2026,-5.00,COFFEE", savings);

        // Then
        (await ListAccountsAsync()).Select(account => (account.Name, account.Balance)).Should().Equal(("Everyday", Money.FromDollars(100m)), ("Savings", Money.FromDollars(95m)));
    }

    [Fact]
    public async Task Given_ABill_When_TheFileHasThePayment_Then_TheBillIsPaid()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var home = await CreateEnvelopeAsync("Home");
        await Bills.AddAsync(Household, "Gym", account, home, Money.FromDollars(20m), new DateOnly(2026, 2, 10), BillFrequency.Monthly, null, CancellationToken.None);

        // When
        await SortFileAsync("10/02/2026,-20.00,FITNESS CLUB");

        // Then
        SavedEvents.OfType<BillPaid>().Should().ContainSingle();
    }

    [Fact]
    public async Task Given_AnEnvelopeOfThatName_When_AFileIsDroppedIn_Then_ItIsUsed()
    {
        // Given
        await CreateEnvelopeAsync("groceries");

        // When
        await SortFileAsync("01/02/2026,-5.00,ALDI");

        // Then
        (await ListSpendingAsync()).Should().BeEquivalentTo(new Dictionary<string, Money>(StringComparer.Ordinal) { ["groceries"] = Money.FromDollars(5m) });
    }

    [Fact]
    public async Task Given_NewCategories_When_AFileIsDroppedIn_Then_TheyAreGrouped()
    {
        // Given
        const string File = "01/02/2026,-5.00,ALDI\n01/02/2026,-60.00,TELSTRA";

        // When
        await SortFileAsync(File);

        // Then
        (await GetMonthBudgetAsync(February)).Envelopes.Select(envelope => (envelope.Name, envelope.Group)).Should().Equal(("Groceries", "Day to day"), ("Phone and internet", "Home"));
    }

    [Fact]
    public async Task Given_SomeShops_When_TheyAreListed_Then_TheOnesNotSortedYetComeFirstAndThenTheMostExpensive()
    {
        // Given
        await SortFileAsync("01/02/2026,-5.00,ZYXW\n01/02/2026,-60.00,ALDI\n01/02/2026,-70.00,COLES\n02/02/2026,-1.00,COLES");

        // When
        var list = await ListShopsAsync();

        // Then
        list.Shops.Should().Equal(
            new ShopSpending("ZYXW", "Not sorted yet", 1, Money.FromDollars(5m)),
            new ShopSpending("COLES", "Groceries", 2, Money.FromDollars(71m)),
            new ShopSpending("ALDI", "Groceries", 1, Money.FromDollars(60m)));
    }

    [Fact]
    public async Task Given_AnEnvelopeOfYourOwn_When_TheShopsAreListed_Then_ItIsAPlaceToMoveThemTo()
    {
        // Given
        await CreateEnvelopeAsync("Pets");

        // When
        var list = await ListShopsAsync();

        // Then
        list.Categories.Should().Equal("Bank fees", "Cash", "Eating out", "Fun and subscriptions", "Groceries", "Health", "Insurance", "Pets", "Phone and internet", "Power, gas and water", "Rent or mortgage", "Shopping", "Transfers", "Transport");
    }

    [Fact]
    public async Task Given_ARefund_When_ItsShopIsMoved_Then_TheRefundMovesToo()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var home = await CreateEnvelopeAsync("Home");
        await Entries.RecordSpendingAsync(Household, account, home, Money.FromDollars(30m), February, "ZYXW", null, CancellationToken.None);
        await Entries.RecordRefundAsync(Household, account, home, Money.FromDollars(10m), February, "ZYXW", null, CancellationToken.None);

        // When
        await MoveShopAsync("ZYXW", "Pets");

        // Then
        (await ListShopsAsync()).Shops.Should().Equal(new ShopSpending("ZYXW", "Pets", 2, Money.FromDollars(20m)));
    }

    [Fact]
    public async Task Given_AShopThatWasNeverVisited_When_ItIsMoved_Then_ItIsRefused()
    {
        // Given
        await SortFileAsync("01/02/2026,-5.00,ALDI");

        // When
        var reason = await AttemptAsync(() => MoveShopAsync("KMART", "Pets"));

        // Then
        reason.Should().Be("Nothing was spent there that can still move.");
    }

    [Fact]
    public async Task Given_AShopFromAnArchivedEnvelope_When_ItIsMoved_Then_ItIsRefused()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var home = await CreateEnvelopeAsync("Home");
        await Budgets.AssignAsync(Household, home, February, Money.FromDollars(30m), CancellationToken.None);
        await Entries.RecordSpendingAsync(Household, account, home, Money.FromDollars(30m), February, "ZYXW", null, CancellationToken.None);
        await Envelopes.ArchiveAsync(Household, home, CancellationToken.None);

        // When
        var reason = await AttemptAsync(() => MoveShopAsync("ZYXW", "Pets"));

        // Then
        reason.Should().Be("Nothing was spent there that can still move.");
    }
}
