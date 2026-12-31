using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.Addresses;
using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Bills;
using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Envelopes;
using BudgetLedger.Application.LookingBack;
using BudgetLedger.Application.PutAway;
using BudgetLedger.Application.Reports;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Application.Tests;

public sealed class AddressTests : AddressTestBase
{
    [Theory]
    [InlineData("GET accounts", typeof(IReadOnlyList<AccountSummary>))]
    [InlineData("GET put-away", typeof(PutAwayList))]
    [InlineData("GET budget/{month}", typeof(MonthBudget))]
    [InlineData("GET entries/{month}", typeof(IReadOnlyList<EntrySummary>))]
    [InlineData("GET entries/find", typeof(IReadOnlyList<EntrySummary>))]
    [InlineData("GET bills", typeof(IReadOnlyList<BillSummary>))]
    [InlineData("GET bills/ahead", typeof(IReadOnlyList<AccountAhead>))]
    [InlineData("GET bills/regular", typeof(IReadOnlyList<RegularPayment>))]
    [InlineData("GET shops", typeof(ShopList))]
    [InlineData("GET spending/{month}", typeof(SpendingReport))]
    [InlineData("GET spending/{month}/{envelopeId:guid}", typeof(IReadOnlyList<MonthTotal>))]
    [InlineData("GET years/{lastMonth}", typeof(YearReport))]
    [InlineData("GET history/{day}", typeof(PastDay))]
    [InlineData("GET changes", typeof(IReadOnlyList<Change>))]
    public async Task Given_ABudget_When_APageLooksAtIt_Then_ItGetsItsOwnKindOfAnswer(string address, Type kind)
    {
        // Given
        (string, object)[] named = [("month", "2026-03"), ("lastMonth", "2026-03"), ("day", "2026-03-01"), ("envelopeId", Food), ("text", "tea")];

        // When
        var reply = await AskAsync(address, body: null, named);

        // Then
        reply.ValueType.Should().Be(kind);
    }

    [Fact]
    public async Task Given_AnEntryWithAnAccent_When_EntriesAreExported_Then_TheFileOpensWellInExcel()
    {
        // Given
        await AskAsync("POST entries/income", new NewIncome(Everyday, Money.FromDollars(5m), March, "Café"));

        // When
        var reply = await AskAsync("GET entries/export");

        // Then
        reply.File.Should().Be(new TextFile("text/csv", "budget.csv", "\uFEFFDate,Kind,Amount,Description,Account,To account,Envelope\r\n2026-03-01,Income,5.00,\"Café\",\"Everyday\",\"\",\"\""));
    }

    [Fact]
    public async Task Given_ABudget_When_TheCalendarIsAskedFor_Then_ItIsACalendarFileWithoutAName()
    {
        // Given
        const string address = "GET bills/calendar.ics";

        // When
        var reply = await AskAsync(address);

        // Then
        reply.File.Should().BeEquivalentTo(new { Type = "text/calendar", Name = (string?)null });
    }

    [Fact]
    public async Task Given_Accounts_When_TheyAreChanged_Then_EachChangeIsSaved()
    {
        // Given
        var opened = await AddAsync("POST accounts", new NewAccount("Card", Money.FromDollars(-20m), March));

        // When
        await AskAsync("PUT accounts/{id:guid}/name", new Named("Rainy day"), ("id", Savings));
        await AskAsync("POST accounts/{id:guid}/reopen", body: null, ("id", OldBank));
        await AskAsync("POST accounts/{id:guid}/close", body: null, ("id", OldBank));

        // Then
        NewEvents.Should().Equal(
            new AccountOpened(opened, "Card", Money.FromDollars(-20m), March),
            new AccountRenamed(Savings, "Rainy day"),
            new AccountReopened(OldBank),
            new AccountClosed(OldBank));
    }

    [Fact]
    public async Task Given_ABalanceThatDiffersFromTheBank_When_ItIsCorrected_Then_TheAccountGetsTheDifference()
    {
        // Given
        var bankSays = new ActualBalance(Money.FromDollars(620m));

        // When
        await AskAsync("PUT accounts/{id:guid}/balance", bankSays, ("id", Savings));

        // Then
        NewEvents.OfType<BalanceCorrected>().Select(corrected => (corrected.AccountId, corrected.Change)).Should().Equal((Savings, Money.FromDollars(120m)));
    }

    [Fact]
    public async Task Given_AnAccountMadeFromABankFile_When_ItsBalanceIsGiven_Then_WhatCameBeforeTheFileIsAdded()
    {
        // Given
        var dayWithoutABalance = new DateOnly(2000, 1, 1);
        var card = await AddAsync("POST accounts", new NewAccount("Card", Money.Zero, dayWithoutABalance));
        await AddAsync("POST entries/spending", new NewSpending(card, Food, Money.FromDollars(30m), March, "Shop"));

        // When
        await AskAsync("POST accounts/{id:guid}/start", new StartingBalance(Money.FromDollars(70m), LastDay: March), ("id", card));

        // Then
        NewEvents.OfType<BalanceCorrected>().Select(corrected => (corrected.AccountId, corrected.Change)).Should().Equal((card, Money.FromDollars(100m)));
    }

    [Fact]
    public async Task Given_Envelopes_When_TheyAreChanged_Then_EachChangeIsSaved()
    {
        // Given
        var created = await AddAsync("POST envelopes", new Named("Pets"));

        // When
        await AskAsync("PUT envelopes/{id:guid}/name", new Named("Groceries"), ("id", Food));
        await AskAsync("PUT envelopes/{id:guid}/goal", new NewGoal(Money.FromDollars(300m), new DateOnly(2026, 12, 1)), ("id", Food));
        await AskAsync("PUT envelopes/{id:guid}/group", new Named("Needs"), ("id", Food));
        await AskAsync("POST envelopes/{id:guid}/archive", body: null, ("id", Unused));
        await AskAsync("POST envelopes/{id:guid}/restore", body: null, ("id", Unused));

        // Then
        NewEvents.Should().Equal(
            new EnvelopeCreated(created, "Pets"),
            new EnvelopeRenamed(Food, "Groceries"),
            new EnvelopeGoalSet(Food, Money.FromDollars(300m), new DateOnly(2026, 12, 1)),
            new EnvelopeGrouped(Food, "Needs"),
            new EnvelopeArchived(Unused),
            new EnvelopeRestored(Unused));
    }

    [Fact]
    public async Task Given_AGapInTheList_When_ManyEnvelopesAreMade_Then_TheRestAreMade()
    {
        // Given
        var many = new NewEnvelopes([new NewEnvelope("Fun", "Extras"), null, new NewEnvelope("Pets", "Extras")]);

        // When
        await AskAsync("POST envelopes/many", many);

        // Then
        NewEvents.OfType<EnvelopeCreated>().Select(envelope => envelope.Name).Should().Equal("Fun", "Pets");
    }

    [Fact]
    public async Task Given_Envelopes_When_MoneyIsSharedOut_Then_ItGoesWhereItWasAskedToGo()
    {
        // Given
        (string, object) march = ("month", "2026-03");

        // When
        await AskAsync("POST budget/{month}/assign", new EnvelopeAmount(Food, Money.FromDollars(10m)), march);
        await AskAsync("POST budget/{month}/assign-many", new EnvelopeAmounts([new EnvelopeAmount(Rent, Money.FromDollars(20m)), null]), march);
        await AskAsync("POST budget/{month}/take-back", new EnvelopeAmount(Rent, Money.FromDollars(5m)), march);
        await AskAsync("POST budget/{month}/move", new MoveAmount(FromEnvelopeId: Rent, ToEnvelopeId: Food, Money.FromDollars(15m)), march);

        // Then
        NewEvents.Should().Equal(
            new MoneyAssigned(Food, March, Money.FromDollars(10m)),
            new MoneyAssigned(Rent, March, Money.FromDollars(20m)),
            new MoneyTakenBack(Rent, March, Money.FromDollars(5m)),
            new MoneyMoved(FromEnvelopeId: Rent, ToEnvelopeId: Food, March, Money.FromDollars(15m)));
    }

    [Fact]
    public async Task Given_LastMonthsPlan_When_TheNextMonthIsPlannedTheSame_Then_BothEnvelopesGetTheSameAgain()
    {
        // Given
        const string nextMonth = "2026-04";

        // When
        await AskAsync("POST budget/{month}/same-as-last-month", body: null, ("month", nextMonth));

        // Then
        NewEvents.Should().Equal(
            new MoneyAssigned(Food, new DateOnly(2026, 4, 1), Money.FromDollars(100m)),
            new MoneyAssigned(Rent, new DateOnly(2026, 4, 1), Money.FromDollars(100m)));
    }

    [Fact]
    public async Task Given_AGoalThatIsShort_When_GoalsAreFilled_Then_ItGetsWhatIsMissing()
    {
        // Given
        await AskAsync("PUT envelopes/{id:guid}/goal", new NewGoal(Money.FromDollars(130m), By: null), ("id", Food));

        // When
        await AskAsync("POST budget/{month}/goals", body: null, ("month", "2026-03"));

        // Then
        NewEvents.OfType<MoneyAssigned>().Should().Equal(new MoneyAssigned(Food, March, Money.FromDollars(30m)));
    }

    [Fact]
    public async Task Given_Overspending_When_ItIsCovered_Then_TheEnvelopeGetsWhatIsMissing()
    {
        // Given
        await AskAsync("POST entries/spending", new NewSpending(Everyday, Food, Money.FromDollars(140m), March, "Shop"));

        // When
        await AskAsync("POST budget/{month}/cover-overspending", body: null, ("month", "2026-03"));

        // Then
        NewEvents.OfType<MoneyAssigned>().Should().Equal(new MoneyAssigned(Food, March, Money.FromDollars(40m)));
    }

    [Fact]
    public async Task Given_Entries_When_TheyAreAdded_Then_EachIsSavedUnderTheIdThatIsReturned()
    {
        // Given
        var (income, spending) = (new NewIncome(Everyday, Money.FromDollars(50m), March, "Pay"), new NewSpending(Everyday, Food, Money.FromDollars(9m), March, "Shop"));

        // When
        var paid = await AddAsync("POST entries/income", income);
        var spent = await AddAsync("POST entries/spending", spending);
        var refunded = await AddAsync("POST entries/refund", spending);
        var moved = await AddAsync("POST entries/transfer", new NewTransfer(FromAccountId: Everyday, ToAccountId: Savings, Money.FromDollars(25m), March, "Save"));
        await AskAsync("POST entries/{id:guid}/undo", body: null, ("id", paid));

        // Then
        NewEvents.Should().Equal(
            new IncomeRecorded(paid, Everyday, Money.FromDollars(50m), March, "Pay"),
            new SpendingRecorded(spent, Everyday, Food, Money.FromDollars(9m), March, "Shop"),
            new RefundRecorded(refunded, Everyday, Food, Money.FromDollars(9m), March, "Shop"),
            new TransferRecorded(moved, FromAccountId: Everyday, ToAccountId: Savings, Money.FromDollars(25m), March, "Save"),
            new EntryUndone(paid));
    }

    [Fact]
    public async Task Given_OnePurchase_When_ItIsSplit_Then_EachEnvelopePaysItsPart()
    {
        // Given
        var purchase = new SplitPurchase(Everyday, March, "Big shop", [new SplitPart(Food, Money.FromDollars(30m)), null, new SplitPart(Rent, Money.FromDollars(12m))]);

        // When
        await AskAsync("POST entries/split", purchase);

        // Then
        NewEvents.OfType<SpendingRecorded>().Select(part => (part.EnvelopeId, part.Amount)).Should().Equal((Food, Money.FromDollars(30m)), (Rent, Money.FromDollars(12m)));
    }

    [Fact]
    public async Task Given_ABill_When_ItIsChangedSkippedAndStopped_Then_EachChangeIsSaved()
    {
        // Given
        var bill = await AddAsync("POST bills", new NewBill("Rent", Everyday, Rent, Money.FromDollars(40m), March, BillFrequency.Monthly, ToAccountId: null));

        // When
        await AskAsync("PUT bills/{id:guid}", new ChangedBill(March, "Flat", Savings, Food, Money.FromDollars(41m), March, BillFrequency.Weekly, ToAccountId: null), ("id", bill));
        await AskAsync("POST bills/{id:guid}/skip", new Skipped(March), ("id", bill));
        await AskAsync("POST bills/{id:guid}/stop", body: null, ("id", bill));

        // Then
        NewEvents.Should().Equal(
            new BillAdded(bill, "Rent", Everyday, Rent, Money.FromDollars(40m), March, BillFrequency.Monthly),
            new BillChanged(bill, "Flat", Savings, Food, Money.FromDollars(41m), March, BillFrequency.Weekly),
            new BillSkipped(bill),
            new BillStopped(bill));
    }

    [Fact]
    public async Task Given_ABillThatWasDueYesterday_When_ItIsPaidToday_Then_TheMoneyIsSpentToday()
    {
        // Given
        var yesterday = new DateOnly(2026, 2, 28);
        var bill = await AddAsync("POST bills", new NewBill("Rent", Everyday, Rent, Money.FromDollars(40m), yesterday, BillFrequency.Monthly, ToAccountId: null));

        // When
        await AskAsync("POST bills/{id:guid}/pay", new Payment(Due: yesterday, Money.FromDollars(42m), PaidOn: March), ("id", bill));

        // Then
        NewEvents.OfType<SpendingRecorded>().Select(paid => (paid.EnvelopeId, paid.Amount, paid.Date)).Should().Equal((Rent, Money.FromDollars(42m), March));
    }

    [Fact]
    public async Task Given_ABankFileForSavings_When_ItIsReadAsMoneyOutIsPlus_Then_ItIsMoneyOut()
    {
        // Given
        var file = new BankCsv("Date,Description,Amount\n01/03/2026,Cafe,4.50", MoneyOutIsPlus: true);

        // When
        var reply = await AskAsync("POST accounts/{accountId:guid}/import/preview", file, ("accountId", Savings));

        // Then
        ((IReadOnlyList<ImportPreviewRow>)reply.Value!).Select(row => row.Amount).Should().Equal(Money.FromDollars(-4.50m));
    }

    [Fact]
    public async Task Given_ChosenRows_When_TheyAreImported_Then_TheyAreSpentFromThatAccount()
    {
        // Given
        var row = new ImportRow(Guid.NewGuid(), March, Money.FromDollars(-4.50m), "Cafe", Food);

        // When
        await AskAsync("POST accounts/{accountId:guid}/import", new ChosenRows([row, null]), ("accountId", Savings));

        // Then
        NewEvents.OfType<SpendingRecorded>().Select(spent => (spent.AccountId, spent.EnvelopeId, spent.Amount)).Should().Equal((Savings, Food, Money.FromDollars(4.50m)));
    }

    [Fact]
    public async Task Given_ABankFile_When_AShopInItIsMoved_Then_ItsSpendingGoesToTheOtherCategory()
    {
        // Given
        await AskAsync("POST bank-file", new FileToSort("01/03/2026,7.00,ZYXW 12", MoneyOutIsPlus: true, AccountId: Savings));

        // When
        await AskAsync("PUT shops", new SortedShop("ZYXW", "Food"));

        // Then
        NewEvents.OfType<SpendingRecorded>().Last().Should().BeEquivalentTo(new { AccountId = Savings, EnvelopeId = Food, Amount = Money.FromDollars(7m) });
    }

    [Theory]
    [InlineData("POST examples")]
    [InlineData("POST examples/clear")]
    public async Task Given_RealMoney_When_ExamplesAreAskedFor_Then_ItIsRefused(string address)
    {
        // Given
        var ask = () => AskAsync(address);

        // When
        var refusal = await Record.ExceptionAsync(ask);

        // Then
        refusal.Should().BeOfType<RefusedException>();
    }

    [Theory]
    [InlineData("GET budget/{month}", "month", "March")]
    [InlineData("GET history/{day}", "day", "yesterday")]
    [InlineData("GET entries/find", "word", "tea")]
    public async Task Given_AnAddressThatCannotBeRead_When_ItIsAsked_Then_ItSaysTheFormatIsWrong(string address, string name, string value)
    {
        // Given
        var ask = () => AskAsync(address, body: null, (name, value));

        // When
        var wrong = await Record.ExceptionAsync(ask);

        // Then
        wrong.Should().BeOfType<FormatException>();
    }
}
