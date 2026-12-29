using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Entries;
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
    [InlineData("Transfer to xx1234 Stan", "TRANSFER TO XX1234 STAN", "Transfers")]
    [InlineData("EFTPOS PURCHASE ZYXW ONLINE 1234 SYDNEY AU Card xx1234", "ZYXW ONLINE", "Not sorted yet")]
    [InlineData("WITHDRAWAL MOBILE 1234567 BPAY CITY COUNCIL", "CITY COUNCIL", "Not sorted yet")]
    [InlineData("WITHDRAWAL BY EFTPOS 1234567 ZYXW BOOKS", "ZYXW BOOKS", "Not sorted yet")]
    [InlineData("WITHDRAWAL ONLINE 1234567 PYMT STAN SMITH", "WITHDRAWAL ONLINE PYMT STAN SMITH", "Not sorted yet")]
    [InlineData("ONLINE T1234567890 JOHN SMITH", "ONLINE JOHN SMITH", "Not sorted yet")]
    [InlineData("OSKO PAYMENT T1234567890 JOHN SMITH", "OSKO PAYMENT JOHN SMITH", "Transfers")]
    [InlineData("WITHDRAWAL ATM 1234 RICHMOND", "ATM", "Cash")]
    [InlineData("Smith Real Estate 0042", "SMITH REAL ESTATE", "Rent or mortgage")]
    [InlineData("SHELLEY'S FLOWERS", "SHELLEYS FLOWERS", "Not sorted yet")]
    [InlineData("VISA PURCHASE 1234", "VISA PURCHASE", "Not sorted yet")]
    [InlineData("WITHDRAWAL ONLINE 1234567 PYMT CREDIT CARD", "WITHDRAWAL ONLINE PYMT CREDIT CARD", "Not sorted yet")]
    [InlineData("ONLINE T1234567890 STAN SMITH", "ONLINE STAN SMITH", "Not sorted yet")]
    [InlineData("ANZ MOBILE BANKING PAYMENT 123456 TO JOHN COLES", "ANZ MOBILE BANKING PAYMENT TO JOHN COLES", "Not sorted yet")]
    [InlineData("Transfer To PayID 0412345678", "TRANSFER TO PAYID 0412345678", "Transfers")]
    [InlineData("ANZ TRANSFER 123456 TO 013225123456789", "ANZ TRANSFER TO 013225123456789", "Transfers")]
    [InlineData("ANZ INTERNET BANKING PAYMENT 123456 TO JOHN SMITH", "ANZ BANKING PAYMENT TO JOHN SMITH", "Not sorted yet")]
    [InlineData("ANZ INTERNET BANKING BPAY CITY COUNCIL 123", "CITY COUNCIL", "Not sorted yet")]
    [InlineData("BPAY 23796 1234567890", "BPAY 23796", "Not sorted yet")]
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
        (await ListAccountsAsync()).Select(account => (account.Name, account.OpenedOn, account.Balance)).Should().Equal(("Everyday", new DateOnly(2000, 1, 1), Money.FromDollars(-10m)));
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

    [Fact]
    public async Task Given_LaterDaysAreThere_When_AFileFillsTheDaysBefore_Then_NoneOfItsLinesAreLost()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        await SortFileAsync("03/02/2026,-5.00,COFFEE\n04/02/2026,-5.00,COFFEE");

        // When
        var sorted = await SortFileAsync("01/02/2026,-5.00,COFFEE\n02/02/2026,-5.00,COFFEE");

        // Then
        sorted.Should().Be(new SortedFile(Added: 2, AlreadyThere: 0, TooEarly: 0, LastDay: new DateOnly(2026, 2, 2)));
    }

    [Theory]
    [InlineData("Transfer to xx1111 rent", "Transfer to xx2222 savings")]
    [InlineData("ANZ MOBILE BANKING PAYMENT 123456 TO LANDLORD", "ANZ MOBILE BANKING PAYMENT 123457 TO PLUMBER")]
    [InlineData("WITHDRAWAL ONLINE 1234567 PYMT LANDLORD", "WITHDRAWAL ONLINE 1234568 PYMT PLUMBER")]
    [InlineData("WITHDRAWAL-OSKO PAYMENT 1234567 J SMITH", "WITHDRAWAL-OSKO PAYMENT 1234568 A JONES")]
    [InlineData("WITHDRAWAL ONLINE 1234567 PYMT STAN", "STAN 4029 SYDNEY")]
    [InlineData("ANZ MOBILE BANKING PAYMENT 123456 TO COLES", "COLES 0456 HAWTHORN")]
    public async Task Given_PaymentsToTwoPeople_When_OneIsMoved_Then_TheOtherStays(string first, string second)
    {
        // Given
        await SortFileAsync($"01/02/2026,-30.00,{first}\n02/02/2026,-5.00,{second}");
        var shop = (await ListShopsAsync()).Shops[0].Name;

        // When
        await MoveShopAsync(shop, "Pets");

        // Then
        (await ListSpendingAsync()).Should().Contain("Pets", Money.FromDollars(30m));
    }

    [Fact]
    public async Task Given_TwoLinesWithOnlyANumber_When_TheyAreSorted_Then_EachKeepsItsNumberAsItsName()
    {
        // Given
        const string File = "Date,Amount,Description\n01/02/2026,-10.00,12345678\n02/02/2026,-5.00,000123";

        // When
        await SortFileAsync(File);

        // Then
        (await ListShopsAsync()).Shops.Select(shop => shop.Name).Should().Equal("12345678", "000123");
    }

    [Fact]
    public async Task Given_APaymentToOnePerson_When_TheNextHasAnotherReceiptNumber_Then_ItIsTheSamePlace()
    {
        // Given
        const string File = "01/02/2026,-30.00,WITHDRAWAL ONLINE 1234567 PYMT LANDLORD\n08/02/2026,-30.00,WITHDRAWAL ONLINE 7654321 PYMT LANDLORD";

        // When
        await SortFileAsync(File);

        // Then
        (await ListShopsAsync()).Shops.Should().Equal(new ShopSpending("WITHDRAWAL ONLINE PYMT LANDLORD", "Not sorted yet", 2, Money.FromDollars(60m)));
    }

    [Fact]
    public async Task Given_AnotherLineForTheSameAmountJustBeforeABill_When_TheFileIsDroppedIn_Then_OnlyTheLineOnTheDayItIsDuePaysIt()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var home = await CreateEnvelopeAsync("Home");
        await Bills.AddAsync(Household, "Gym", account, home, Money.FromDollars(20m), new DateOnly(2026, 2, 10), BillFrequency.Monthly, null, CancellationToken.None);

        // When
        await SortFileAsync("09/02/2026,-20.00,ALDI 45\n10/02/2026,-20.00,FITNESS CLUB");

        // Then
        (await ListSpendingAsync()).Should().BeEquivalentTo(new Dictionary<string, Money>(StringComparer.Ordinal)
        {
            ["Groceries"] = Money.FromDollars(20m),
            ["Home"] = Money.FromDollars(20m),
        });
    }

    [Fact]
    public async Task Given_ACardsFile_When_NobodySaidHowItShowsMoneyOut_Then_ItAsks()
    {
        // Given
        const string File = "01/02/2026,20.00,ALDI\n02/02/2026,30.00,KMART\n03/02/2026,-500.00,PAYMENT THANKYOU";

        // When
        var reason = await AttemptAsync(() => SortFileAsync(File));

        // Then
        reason.Should().Be("Most of this file looks like money coming in. Choose how it shows money out, then try again.");
    }

    [Theory]
    [InlineData(true, 0, 50)]
    [InlineData(false, 50, 0)]
    public async Task Given_MostlyPlusSigns_When_SomebodySaidWhatTheyMean_Then_TheyAreUsedThatWay(bool moneyOutIsPlus, int cameIn, int wentOut)
    {
        // Given
        const string File = "01/02/2026,+20.00,ALDI\n02/02/2026,+30.00,KMART";

        // When
        await SortFileAsync(File, moneyOutIsPlus: moneyOutIsPlus);

        // Then
        (await ListAccountsAsync()).Single().Balance.Should().Be(Money.FromDollars(cameIn - wentOut));
    }

    [Fact]
    public async Task Given_TheNewestVisitWasSplit_When_TheShopIsMoved_Then_TheNextFileFollows()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        await SortFileAsync("01/02/2026,-10.00,ZYXW 12");
        var home = await CreateEnvelopeAsync("Home");
        var fun = await CreateEnvelopeAsync("Fun");
        await Entries.SplitSpendingAsync(Household, account, new DateOnly(2026, 2, 5), "ZYXW", [new SplitPart(home, Money.FromDollars(1m)), new SplitPart(fun, Money.FromDollars(2m))], CancellationToken.None);

        // When
        await MoveShopAsync("ZYXW", "Pets");
        await SortFileAsync("20/02/2026,-7.00,ZYXW 99");

        // Then
        (await ListSpendingAsync()).Should().Contain("Pets", Money.FromDollars(17m));
    }

    [Fact]
    public async Task Given_TheNewestVisitWasFromAClosedAccount_When_TheShopIsMoved_Then_TheNextFileFollows()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);
        var old = await OpenAccountAsync("Old", 5m);
        var everyday = (await ListAccountsAsync()).Single(account => account.Name.Equals("Everyday", StringComparison.Ordinal)).Id;
        await SortFileAsync("01/02/2026,-10.00,ZYXW 12", everyday);
        await SortFileAsync("05/02/2026,-5.00,ZYXW 12", old);
        await Accounts.CloseAsync(Household, old, CancellationToken.None);

        // When
        await MoveShopAsync("ZYXW", "Pets");
        await SortFileAsync("20/02/2026,-7.00,ZYXW 99");

        // Then
        (await ListSpendingAsync()).Should().Contain("Pets", Money.FromDollars(17m));
    }

    [Theory]
    [InlineData("***")]
    [InlineData("")]
    public async Task Given_ALineThatNamesNoShop_When_ShopsAreListed_Then_ItCanStillBeSorted(string description)
    {
        // Given
        var file = $"Date,Amount,Description\n01/02/2026,-10.00,{description}";

        // When
        await SortFileAsync(file);

        // Then
        (await ListShopsAsync()).Shops.Should().Equal(new ShopSpending("NO DESCRIPTION", "Not sorted yet", 1, Money.FromDollars(10m)));
    }

    [Fact]
    public async Task Given_AFileWhoseLinesAddUpToNothing_When_ItIsSentTwiceAtOnce_Then_ItCountsOnce()
    {
        // Given
        await OpenAccountAsync("Everyday", 100m);

        // When
        var reason = await AttemptAsync(() => SortFileTwiceAtOnceAsync("01/02/2026,-50.00,ALDI\n01/02/2026,+50.00,PAY"));

        // Then
        reason.Should().Be("Something else was saved at the same moment. Try again.");
    }

    [Fact]
    public async Task Given_ANewerFileCameFirst_When_AnOlderOneIsDroppedIn_Then_AllItsLinesAreAdded()
    {
        // Given
        await SortFileAsync("10/02/2026,-5.00,COFFEE");

        // When
        var sorted = await SortFileAsync("01/12/2025,-5.00,COFFEE\n02/12/2025,-5.00,COFFEE");

        // Then
        sorted.Should().Be(new SortedFile(Added: 2, AlreadyThere: 0, TooEarly: 0, LastDay: new DateOnly(2025, 12, 2)));
    }

    [Fact]
    public async Task Given_ALineForTheSameAmountJustBeforeTheFile_When_TheFileHasABillsPayment_Then_TheBillIsPaid()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var home = await CreateEnvelopeAsync("Home");
        await SortFileAsync("06/02/2026,-20.00,ALDI 45\n09/02/2026,-20.00,ALDI 45");
        await Bills.AddAsync(Household, "Gym", account, home, Money.FromDollars(20m), new DateOnly(2026, 2, 10), BillFrequency.Monthly, null, CancellationToken.None);

        // When
        await SortFileAsync("10/02/2026,-20.00,FITNESS CLUB");

        // Then
        SavedEvents.OfType<BillPaid>().Should().ContainSingle();
    }

    [Fact]
    public async Task Given_ANearerLineOutsideTheFile_When_ALineWasDatedAgain_Then_ItIsNotCountedTwice()
    {
        // Given
        await SortFileAsync("04/02/2026,-5.00,COFFEE\n04/02/2026,-1.00,PEN\n07/02/2026,-5.00,COFFEE");

        // When
        var sorted = await SortFileAsync("04/02/2026,-1.00,PEN\n06/02/2026,-5.00,COFFEE");

        // Then
        sorted.Should().Be(new SortedFile(Added: 0, AlreadyThere: 2, TooEarly: 0, LastDay: new DateOnly(2026, 2, 6)));
    }

    [Fact]
    public async Task Given_AWeeklyBillPaidLateOnce_When_AnotherLineIsNearItsNextDate_Then_TheLineOnThatDatePaysIt()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        var home = await CreateEnvelopeAsync("Home");
        await Bills.AddAsync(Household, "Gym", account, home, Money.FromDollars(20m), February, BillFrequency.Weekly, null, CancellationToken.None);

        // When
        await SortFileAsync("02/02/2026,-20.00,FITNESS CLUB\n07/02/2026,-20.00,ALDI 45\n08/02/2026,-20.00,FITNESS CLUB");

        // Then
        (await ListSpendingAsync()).Should().BeEquivalentTo(new Dictionary<string, Money>(StringComparer.Ordinal)
        {
            ["Home"] = Money.FromDollars(40m),
            ["Groceries"] = Money.FromDollars(20m),
        });
    }

    [Fact]
    public async Task Given_TheNewestVisitWasSplit_When_TheShopIsMoved_Then_ItIsListedWhereItMovedTo()
    {
        // Given
        await SortFileAsync("01/02/2026,-10.00,ZYXW 12");
        var account = (await ListAccountsAsync()).Single().Id;
        var home = await CreateEnvelopeAsync("Home");
        var fun = await CreateEnvelopeAsync("Fun");
        await Entries.SplitSpendingAsync(Household, account, new DateOnly(2026, 2, 5), "ZYXW", [new SplitPart(home, Money.FromDollars(1m)), new SplitPart(fun, Money.FromDollars(2m))], CancellationToken.None);

        // When
        await MoveShopAsync("ZYXW", "Pets");

        // Then
        (await ListShopsAsync()).Shops.Should().Equal(new ShopSpending("ZYXW", "Pets", 3, Money.FromDollars(13m)));
    }

    [Fact]
    public async Task Given_AFileWithOnlyMoneyMovedToSavings_When_ItIsSentTwiceAtOnce_Then_ItCountsOnce()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 1000m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, Money.FromDollars(500m), new DateOnly(2026, 2, 10), BillFrequency.Monthly, savings, CancellationToken.None);

        // When
        var reason = await AttemptAsync(() => SortFileTwiceAtOnceAsync("10/02/2026,-500.00,TO SAVINGS", everyday));

        // Then
        reason.Should().Be("Something else was saved at the same moment. Try again.");
    }

    [Fact]
    public async Task Given_AFileWithMoneyMovedToSavingsAndBack_When_ItIsSentTwiceAtOnce_Then_ItCountsOnce()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 1000m);
        var savings = await OpenAccountAsync("Savings", 1000m);
        await Bills.AddAsync(Household, "Save", everyday, null, Money.FromDollars(500m), new DateOnly(2026, 2, 10), BillFrequency.Monthly, savings, CancellationToken.None);
        await Bills.AddAsync(Household, "Take back", savings, null, Money.FromDollars(500m), new DateOnly(2026, 2, 12), BillFrequency.Monthly, everyday, CancellationToken.None);

        // When
        var reason = await AttemptAsync(() => SortFileTwiceAtOnceAsync("10/02/2026,-500.00,TO SAVINGS\n12/02/2026,500.00,FROM SAVINGS", everyday));

        // Then
        reason.Should().Be("Something else was saved at the same moment. Try again.");
    }

    [Fact]
    public async Task Given_ATransferThatTheOtherAccountAlreadyHas_When_TheFileIsSorted_Then_ItsLineIsLeftOutAndNotSpending()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, Money.FromDollars(5m), new DateOnly(2026, 2, 1), BillFrequency.Monthly, savings, CancellationToken.None);
        await Accounts.CorrectBalanceAsync(Household, savings, Money.FromDollars(5m), CancellationToken.None);

        // When
        var sorted = await SortFileAsync("01/02/2026,-5.00,Transfer", everyday);

        // Then
        (sorted.Added, sorted.TooEarly).Should().Be((0, 1));
    }
}
