using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Entries;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

public sealed class ImportTests : ApplicationTestBase
{
    private static readonly Money FiveDollars = Money.FromDollars(5m);
    private static readonly Money FiveDollarsOut = Money.FromDollars(-5m);

    [Fact]
    public async Task Given_SomeLinesAlreadyRecorded_When_Previewed_Then_EachEntryAccountsForOneLine()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var coffee = NewEntry(EntryKind.Spending, "Typed in by hand", account);

        // When
        var rows = await PreviewImportAsync(account, "01/02/2026,-5.00,Coffee\n01/02/2026,-5.00,Coffee\n01/02/2026,5.00,Coffee", coffee);

        // Then
        rows.Select(row => row.Status).Should().Equal(ImportStatus.AlreadyThere, ImportStatus.New, ImportStatus.New);
    }

    [Theory]
    [InlineData(EntryKind.Income, "+5.00", ImportStatus.AlreadyThere)]
    [InlineData(EntryKind.Refund, "+5.00", ImportStatus.AlreadyThere)]
    [InlineData(EntryKind.Spending, "-5.00", ImportStatus.AlreadyThere)]
    [InlineData(EntryKind.Transfer, "-5.00", ImportStatus.AlreadyThere)]
    [InlineData(EntryKind.Income, "-5.00", ImportStatus.New)]
    public async Task Given_AnEntryOfEachKind_When_ALineIsPreviewed_Then_ItMatchesOnlyMoneyGoingTheSameWay(EntryKind kind, string amount, ImportStatus expected)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var entry = NewEntry(kind, "Same", account);

        // When
        var rows = await PreviewImportAsync(account, $"01/02/2026,{amount},Same", entry);

        // Then
        rows.Single().Status.Should().Be(expected);
    }

    [Theory]
    [InlineData("28/01/2026", false)]
    [InlineData("29/01/2026", true)]
    [InlineData("31/01/2026", true)]
    [InlineData("01/02/2026", false)]
    [InlineData("04/02/2026", true)]
    [InlineData("05/02/2026", false)]
    public async Task Given_AnEntry_When_ALineForTheSameAmountIsPreviewed_Then_OnlyOneUpToThreeDaysApartIsSimilar(string date, bool expected)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var coffee = NewEntry(EntryKind.Spending, "Typed in by hand", account) with { Date = new DateOnly(2026, 2, 1) };

        // When
        var rows = await PreviewImportAsync(account, $"{date},-5.00,Coffee", coffee);

        // Then
        rows.Single().SimilarOn.HasValue.Should().Be(expected);
    }

    [Fact]
    public async Task Given_OneEntry_When_SeveralLinesAreNearIt_Then_OnlyTheNearestIsSimilar()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var coffee = NewEntry(EntryKind.Spending, "Typed in by hand", account) with { Date = new DateOnly(2026, 2, 1) };

        // When
        var rows = await PreviewImportAsync(account, "04/02/2026,-5.00,A\n02/02/2026,-5.00,B\n03/02/2026,-5.00,C", coffee);

        // Then
        rows.Select(row => (row.Description, row.SimilarOn)).Should().Equal(("A", null), ("B", new DateOnly(2026, 2, 1)), ("C", null));
    }

    [Fact]
    public async Task Given_OneEntry_When_ALaterLineIsOnItsDay_Then_AnEarlierLineIsNotSimilar()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var coffee = NewEntry(EntryKind.Spending, "Typed in by hand", account) with { Date = new DateOnly(2026, 2, 1) };

        // When
        var rows = await PreviewImportAsync(account, "02/02/2026,-5.00,A\n01/02/2026,-5.00,B", coffee);

        // Then
        rows.Select(row => (row.Status, row.SimilarOn)).Should().Equal((ImportStatus.New, null), (ImportStatus.AlreadyThere, null));
    }

    [Fact]
    public async Task Given_ACorrectedBalance_When_LinesFromAroundThatDayArePreviewed_Then_EarlierOnesMayAlreadyBeIncluded()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var otherAccount = await OpenAccountAsync("Savings", 0m);
        var correction = NewEntry(EntryKind.Correction, "", account);
        var elsewhere = NewEntry(EntryKind.Correction, "", otherAccount) with { Date = FirstOfMarch };
        var coffee = NewEntry(EntryKind.Income, "Typed in", account) with { Amount = new Money(7_00) };

        // When
        var rows = await PreviewImportAsync(account, "31/01/2026,+5.00,A\n01/02/2026,+5.00,B\n01/02/2026,+7.00,C\n02/02/2026,+5.00,D", correction, elsewhere, coffee);

        // Then
        rows.Select(row => row.Status).Should().Equal(ImportStatus.BeforeCorrection, ImportStatus.BeforeCorrection, ImportStatus.AlreadyThere, ImportStatus.New);
    }

    [Fact]
    public async Task Given_ATransferFromAnotherAccount_When_ItsArrivalIsPreviewed_Then_ItIsAlreadyThere()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var transfer = NewEntry(EntryKind.Transfer, "Save", everyday) with { ToAccountId = savings };

        // When
        var rows = await PreviewImportAsync(savings, "01/02/2026,+5.00,From everyday", transfer);

        // Then
        rows.Single().Status.Should().Be(ImportStatus.AlreadyThere);
    }

    [Fact]
    public async Task Given_APurchaseSplitBetweenEnvelopes_When_ItsLineIsPreviewed_Then_TheWholePriceIsAlreadyThere()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var splitId = Guid.CreateVersion7();
        var food = NewEntry(EntryKind.Spending, "Shop", account) with { SplitId = splitId, Amount = new Money(30_00) };
        var home = NewEntry(EntryKind.Spending, "Shop", account) with { SplitId = splitId, Amount = new Money(12_50) };

        // When
        var rows = await PreviewImportAsync(account, "01/02/2026,-42.50,SHOP\n01/02/2026,-30.00,OTHER", food, home);

        // Then
        rows.Select(row => row.Status).Should().Equal(ImportStatus.AlreadyThere, ImportStatus.New);
    }

    [Fact]
    public async Task Given_ASplitPurchaseWithOnePartMovedToTheNextDay_When_ItsLineIsPreviewed_Then_ItIsStillOnePurchase()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var splitId = Guid.CreateVersion7();
        var food = NewEntry(EntryKind.Spending, "Shop", account) with { SplitId = splitId, Date = new DateOnly(2026, 2, 2), Amount = new Money(30_00) };
        var home = NewEntry(EntryKind.Spending, "Shop", account) with { SplitId = splitId, Date = new DateOnly(2026, 2, 1), Amount = new Money(12_50) };

        // When
        var rows = await PreviewImportAsync(account, "01/02/2026,-42.50,SHOP\n02/02/2026,-30.00,OTHER", food, home);

        // Then
        rows.Select(row => (row.Status, row.SimilarOn)).Should().Equal((ImportStatus.New, new DateOnly(2026, 2, 2)), (ImportStatus.New, null));
    }

    [Fact]
    public async Task Given_AnotherAccountsEntry_When_ALineLikeItIsPreviewed_Then_ItIsNew()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var card = await OpenAccountAsync("Card", 0m);
        var entry = NewEntry(EntryKind.Spending, "Coffee", card);

        // When
        var rows = await PreviewImportAsync(everyday, "01/02/2026,-5.00,Coffee", entry);

        // Then
        rows.Single().Status.Should().Be(ImportStatus.New);
    }

    [Fact]
    public async Task Given_LinesAroundTheOpeningDay_When_Previewed_Then_OnlyThoseBeforeItAreMarked()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);

        // When
        var rows = await PreviewImportAsync(account, "31/12/2025,-5.00,Coffee\n01/01/2026,-5.00,Coffee");

        // Then
        rows.Select(row => row.Status).Should().Equal(ImportStatus.BeforeOpening, ImportStatus.New);
    }

    [Fact]
    public async Task Given_SpendingAtTheSamePlaceBefore_When_Previewed_Then_TheLatestEnvelopeStillInUseIsSuggestedForMoneyOut()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var archived = await CreateEnvelopeAsync("Old");
        var food = await CreateEnvelopeAsync("Food");
        var fun = await CreateEnvelopeAsync("Fun");
        await Envelopes.ArchiveAsync(Household, archived, CancellationToken.None);
        Entry[] newestFirst =
        [
            NewEntry(EntryKind.Spending, "Aldi", account) with { EnvelopeId = archived },
            NewEntry(EntryKind.Spending, "Aldi", account) with { EnvelopeId = food },
            NewEntry(EntryKind.Spending, "Aldi", account) with { EnvelopeId = fun },
        ];

        // When
        var rows = await PreviewImportAsync(account, "02/02/2026,-9.00,ALDI\n02/02/2026,9.00,Aldi\n02/02/2026,-9.00,Cinema", newestFirst);

        // Then
        rows.Select(row => row.EnvelopeId).Should().Equal(food, null, null);
    }

    [Fact]
    public async Task Given_AClosedAccount_When_Previewed_Then_ItIsRefused()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        await Accounts.CloseAsync(Household, account, CancellationToken.None);

        // When
        var preview = () => PreviewImportAsync(account, "01/02/2026,-5.00,Coffee");

        // Then
        await preview.Should().ThrowAsync<RefusedException>().WithMessage("That account doesn't exist or is closed.");
    }

    [Fact]
    public async Task Given_EachKindOfLine_When_Imported_Then_EachBecomesTheRightEntry()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var other = await OpenAccountAsync("Savings", 0m);
        var envelope = await CreateEnvelopeAsync("Food");

        // When
        await ImportAsync(
            account,
            NewRow(FiveDollars, "Pay"),
            NewRow(FiveDollarsOut, "Shop") with { EnvelopeId = envelope },
            NewRow(FiveDollars, "Refund") with { EnvelopeId = envelope },
            NewRow(FiveDollarsOut, "To savings") with { OtherAccountId = other },
            NewRow(FiveDollars, "From savings") with { OtherAccountId = other });

        // Then
        SavedEvents.TakeLast(5).Should().BeEquivalentTo(
            new LedgerEvent[]
            {
                new IncomeRecorded(Guid.Empty, account, FiveDollars, February, "Pay"),
                new SpendingRecorded(Guid.Empty, account, envelope, FiveDollars, February, "Shop"),
                new RefundRecorded(Guid.Empty, account, envelope, FiveDollars, February, "Refund"),
                new TransferRecorded(Guid.Empty, account, other, FiveDollars, February, "To savings"),
                new TransferRecorded(Guid.Empty, other, account, FiveDollars, February, "From savings"),
            },
            compare => compare.PreferringRuntimeMemberTypes().ComparingRecordsByMembers().WithStrictOrdering().Excluding(member => member.Name == "EntryId"));
    }

    [Fact]
    public async Task Given_AnImport_When_SentAgain_Then_ItIsRefused()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var row = NewRow(FiveDollars, "Pay");
        await ImportAsync(account, row);

        // When
        var again = () => ImportAsync(account, row);

        // Then
        await again.Should().ThrowAsync<RefusedException>().WithMessage("Pay on 1 Feb: That was already saved.");
    }

    [Fact]
    public async Task Given_OneLineWithoutAnEnvelope_When_Imported_Then_NothingIsSaved()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);

        // When
        var import = () => ImportAsync(account, NewRow(FiveDollars, "Pay"), NewRow(FiveDollarsOut, "Shop"));

        // Then
        await import.Should().ThrowAsync<RefusedException>().WithMessage("Shop on 1 Feb: Choose an envelope.");
    }

    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public async Task Given_AnAbsurdAmount_When_Imported_Then_ItIsRefused(long cents)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var envelope = await CreateEnvelopeAsync("Food");

        // When
        var import = () => ImportAsync(account, NewRow(new Money(cents), "Absurd") with { EnvelopeId = envelope });

        // Then
        await import.Should().ThrowAsync<RefusedException>().WithMessage("Absurd on 1 Feb: That amount is too large.");
    }

    [Fact]
    public async Task Given_MoreLinesThanAFileCanHave_When_Imported_Then_ItIsRefused()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var rows = Enumerable.Range(0, 2001).Select(_ => NewRow(FiveDollars, "Pay")).ToArray();

        // When
        var import = () => ImportAsync(account, rows);

        // Then
        await import.Should().ThrowAsync<RefusedException>().WithMessage("You can import up to 2000 lines at a time.");
    }

    private static Entry NewEntry(EntryKind kind, string description, Guid accountId) =>
        new(Guid.NewGuid(), Household, kind, February, FiveDollars, description, accountId);

    [Fact]
    public async Task Given_AWeeklyBill_When_ItsLinesArePreviewed_Then_EachThatFitsItsNextDateIsForTheBill()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var bill = await Bills.AddAsync(Household, "Gym", account, await CreateEnvelopeAsync("Fun"), FiveDollars, new DateOnly(2026, 2, 9), BillFrequency.Weekly, null, CancellationToken.None);

        // When
        var rows = await PreviewImportAsync(account, "20/02/2026,-5.00,D\n13/02/2026,-5.00,C\n12/02/2026,+5.00,B\n12/02/2026,-5.00,A\n05/02/2026,-5.00,Early");

        // Then
        rows.Select(row => (row.Description, row.BillId)).Should().Equal(("D", bill), ("C", bill), ("B", null), ("A", bill), ("Early", null));
    }

    [Fact]
    public async Task Given_TwoWeeklyBillsForTheSameAmount_When_TheirLinesArePreviewed_Then_EachIsForItsOwnBill()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var fun = await CreateEnvelopeAsync("Fun");
        var monday = await Bills.AddAsync(Household, "Gym", account, fun, FiveDollars, new DateOnly(2026, 2, 9), BillFrequency.Weekly, null, CancellationToken.None);
        var friday = await Bills.AddAsync(Household, "Pool", account, fun, FiveDollars, new DateOnly(2026, 2, 13), BillFrequency.Weekly, null, CancellationToken.None);

        // When
        var rows = await PreviewImportAsync(account, "09/02/2026,-5.00,A\n13/02/2026,-5.00,B\n16/02/2026,-5.00,C\n20/02/2026,-5.00,D");

        // Then
        rows.Select(row => row.BillId).Should().Equal(monday, friday, monday, friday);
    }

    [Theory]
    [InlineData("13/02/2026,-5.00,A\n14/02/2026,-5.00,B", "Gym", "Pool")]
    [InlineData("13/02/2026,-5.00,A\n13/02/2026,-5.00,B", "Gym", "Pool")]
    [InlineData("11/02/2026,-5.00,A\n14/02/2026,-5.00,B", "Gym", "Pool")]
    public async Task Given_BillsForTheSameAmountDueOnThe11thAndThe14th_When_OneIsPaidLate_Then_TheyKeepTheirOrder(string csv, string first, string second)
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var fun = await CreateEnvelopeAsync("Fun");
        await Bills.AddAsync(Household, "Pool", account, fun, FiveDollars, new DateOnly(2026, 2, 14), BillFrequency.Monthly, null, CancellationToken.None);
        await Bills.AddAsync(Household, "Gym", account, fun, FiveDollars, new DateOnly(2026, 2, 11), BillFrequency.Monthly, null, CancellationToken.None);
        var names = (await ListBillsAsync()).ToDictionary(bill => bill.Id, bill => bill.Name);

        // When
        var rows = await PreviewImportAsync(account, csv);

        // Then
        rows.Select(row => names[row.BillId!.Value]).Should().Equal(first, second);
    }

    [Fact]
    public async Task Given_ALineOnTheDayOneBillIsDue_When_AnotherWasDueJustBefore_Then_ItIsForTheOneDueThatDay()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var fun = await CreateEnvelopeAsync("Fun");
        await Bills.AddAsync(Household, "Gym", account, fun, FiveDollars, new DateOnly(2026, 2, 11), BillFrequency.Monthly, null, CancellationToken.None);
        var pool = await Bills.AddAsync(Household, "Pool", account, fun, FiveDollars, new DateOnly(2026, 2, 14), BillFrequency.Monthly, null, CancellationToken.None);

        // When
        var rows = await PreviewImportAsync(account, "14/02/2026,-5.00,A");

        // Then
        rows.Single().BillId.Should().Be(pool);
    }

    [Fact]
    public async Task Given_ALineThatIsAlreadyThere_When_Previewed_Then_TheNextLineIsForTheBill()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var bill = await Bills.AddAsync(Household, "Gym", account, await CreateEnvelopeAsync("Fun"), FiveDollars, February, BillFrequency.Monthly, null, CancellationToken.None);
        var recorded = NewEntry(EntryKind.Spending, "Coffee", account) with { Date = February };

        // When
        var rows = await PreviewImportAsync(account, "01/02/2026,-5.00,Coffee\n01/02/2026,-5.00,Gym", recorded);

        // Then
        rows.Select(row => row.BillId).Should().Equal(null, bill);
    }

    [Fact]
    public async Task Given_RegularPay_When_ItsLineIsPreviewed_Then_OnlyMoneyInIsForIt()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var pay = await Bills.AddAsync(Household, "Pay", account, null, FiveDollars, February, BillFrequency.Monthly, null, CancellationToken.None);

        // When
        var rows = await PreviewImportAsync(account, "01/02/2026,-5.00,Coffee\n01/02/2026,+5.00,Pay\n01/02/2026,+6.00,Refund");

        // Then
        rows.Select(row => row.BillId).Should().Equal(null, pay, null);
    }

    [Fact]
    public async Task Given_ABillThatWasTypedInAndOneFromAnotherAccount_When_Previewed_Then_NoLineIsForThem()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var otherAccount = await OpenAccountAsync("Savings", 0m);
        var fun = await CreateEnvelopeAsync("Fun");
        await Bills.AddAsync(Household, "Gym", account, fun, FiveDollars, February, BillFrequency.Monthly, null, CancellationToken.None);
        await Bills.AddAsync(Household, "Club", otherAccount, fun, Money.FromDollars(6m), February, BillFrequency.Monthly, null, CancellationToken.None);
        var typedIn = NewEntry(EntryKind.Spending, "Gym", account) with { Date = February.AddDays(1) };

        // When
        var rows = await PreviewImportAsync(account, "01/02/2026,-5.00,Gym\n01/02/2026,-6.00,Club", typedIn);

        // Then
        rows.Should().OnlyContain(row => row.BillId == null);
    }

    [Fact]
    public async Task Given_ABillWhoseEnvelopeWasArchived_When_ItsLineIsPreviewed_Then_ItIsNotForTheBill()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var fun = await CreateEnvelopeAsync("Fun");
        await Bills.AddAsync(Household, "Gym", account, fun, FiveDollars, February, BillFrequency.Monthly, null, CancellationToken.None);
        await Envelopes.ArchiveAsync(Household, fun, CancellationToken.None);

        // When
        var rows = await PreviewImportAsync(account, "01/02/2026,-5.00,Gym");

        // Then
        rows.Single().BillId.Should().BeNull();
    }

    [Fact]
    public async Task Given_AWeeklyBill_When_TwoOfItsLinesAreImportedNewestFirst_Then_ItIsDueTwoWeeksLaterForTheNewestAmount()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var bill = new PaidBill(await Bills.AddAsync(Household, "Gym", account, await CreateEnvelopeAsync("Fun"), FiveDollars, February, BillFrequency.Weekly, null, CancellationToken.None), February);

        // When
        await ImportAsync(
            account,
            NewRow(Money.FromDollars(-7m), "GYM") with { Date = new DateOnly(2026, 2, 8), Bill = bill },
            NewRow(FiveDollarsOut, "GYM") with { Bill = bill });

        // Then
        (await ListBillsAsync()).Select(each => (each.Due, each.Amount)).Should().Equal((new DateOnly(2026, 2, 15), Money.FromDollars(7m)));
    }

    [Fact]
    public async Task Given_RegularPay_When_ItsLineIsImported_Then_TheIncomeIsRecorded()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var pay = new PaidBill(await Bills.AddAsync(Household, "Pay", account, null, FiveDollars, February, BillFrequency.Monthly, null, CancellationToken.None), February);

        // When
        await ImportAsync(account, NewRow(FiveDollars, "SALARY") with { Bill = pay });

        // Then
        (await ListAccountsAsync()).Single().Balance.Should().Be(FiveDollars);
    }

    [Theory]
    [InlineData("Everyday", "-5.00")]
    [InlineData("Savings", "+5.00")]
    public async Task Given_ARegularTransfer_When_EitherAccountsLineIsPreviewed_Then_ItIsForTheTransfer(string accountName, string amount)
    {
        // Given
        var accounts = new Dictionary<string, Guid>(StringComparer.Ordinal) { ["Everyday"] = await OpenAccountAsync("Everyday", 0m), ["Savings"] = await OpenAccountAsync("Savings", 0m) };
        var save = await Bills.AddAsync(Household, "Save", accounts["Everyday"], null, FiveDollars, February, BillFrequency.Monthly, accounts["Savings"], CancellationToken.None);

        // When
        var rows = await PreviewImportAsync(accounts[accountName], $"01/02/2026,{amount},Transfer");

        // Then
        rows.Single().BillId.Should().Be(save);
    }

    [Theory]
    [InlineData("Everyday", -5)]
    [InlineData("Savings", 5)]
    public async Task Given_ARegularTransfer_When_EitherAccountsLineIsImported_Then_TheMoneyMoves(string accountName, int dollars)
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var save = new PaidBill(await Bills.AddAsync(Household, "Save", everyday, null, FiveDollars, February, BillFrequency.Monthly, savings, CancellationToken.None), February);
        var account = string.Equals(accountName, "Everyday", StringComparison.Ordinal) ? everyday : savings;

        // When
        await ImportAsync(account, NewRow(Money.FromDollars(dollars), "TRANSFER") with { Bill = save });

        // Then
        (await ListAccountsAsync()).Select(each => each.Balance).Should().Equal(FiveDollarsOut, FiveDollars);
    }

    [Fact]
    public async Task Given_ATransferToAnAccountThatWasClosed_When_ItsLineIsPreviewed_Then_ItIsNotForTheTransfer()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, FiveDollars, February, BillFrequency.Monthly, savings, CancellationToken.None);
        await Accounts.CloseAsync(Household, savings, CancellationToken.None);

        // When
        var rows = await PreviewImportAsync(everyday, "01/02/2026,-5.00,Transfer");

        // Then
        rows.Single().BillId.Should().BeNull();
    }

    [Theory]
    [InlineData("31/01/2026", ImportStatus.BeforeOpening, false)]
    [InlineData("01/02/2026", ImportStatus.New, true)]
    public async Task Given_ATransferToANewAccount_When_ItsLineIsPreviewed_Then_ItIsOnlyForTheTransferOnceTheAccountIsOpen(string date, ImportStatus status, bool isForTransfer)
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await Accounts.OpenAsync(Household, "Savings", Money.Zero, February, CancellationToken.None);
        await Bills.AddAsync(Household, "Save", everyday, null, FiveDollars, February, BillFrequency.Monthly, savings, CancellationToken.None);

        // When
        var rows = await PreviewImportAsync(everyday, $"{date},-5.00,Transfer");

        // Then
        rows.Select(row => (row.Status, row.BillId.HasValue)).Should().Equal((status, isForTransfer));
    }

    [Theory]
    [InlineData("31/01/2026", ImportStatus.BeforeCorrection, false)]
    [InlineData("01/02/2026", ImportStatus.BeforeCorrection, false)]
    [InlineData("02/02/2026", ImportStatus.New, true)]
    public async Task Given_TheOtherAccountWasMatchedWithTheBank_When_ATransfersLineIsPreviewed_Then_ItIsOnlyForTheTransferAfterThatDay(string date, ImportStatus status, bool isForTransfer)
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, FiveDollars, February, BillFrequency.Monthly, savings, CancellationToken.None);
        var correction = NewEntry(EntryKind.Correction, "Matched the bank", savings) with { Date = February };

        // When
        var rows = await PreviewImportAsync(everyday, $"{date},-5.00,Transfer", correction);

        // Then
        rows.Select(row => (row.Status, row.BillId.HasValue)).Should().Equal((status, isForTransfer));
    }

    [Fact]
    public async Task Given_TheOtherAccountWasMatchedWithTheBank_When_LinesBeforeAndAfterArePreviewed_Then_TheLaterOnesAreStillForTheTransfer()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, FiveDollars, February, BillFrequency.Weekly, savings, CancellationToken.None);
        var correction = NewEntry(EntryKind.Correction, "Matched the bank", savings) with { Date = February };

        // When
        var rows = await PreviewImportAsync(everyday, "01/02/2026,-5.00,Transfer\n08/02/2026,-5.00,Transfer\n15/02/2026,-5.00,Transfer", correction);

        // Then
        rows.OrderBy(row => row.Date).Select(row => row.BillId.HasValue).Should().Equal(false, true, true);
    }

    [Fact]
    public async Task Given_ABillAndATransferThatCannotHappenForTheSameAmount_When_ALineIsPreviewed_Then_ItIsForTheBill()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await Bills.AddAsync(Household, "Save", everyday, null, FiveDollars, February, BillFrequency.Monthly, savings, CancellationToken.None);
        var phone = await Bills.AddAsync(Household, "Phone", everyday, groceries, FiveDollars, February, BillFrequency.Monthly, null, CancellationToken.None);
        var correction = NewEntry(EntryKind.Correction, "Matched the bank", savings) with { Date = February };

        // When
        var rows = await PreviewImportAsync(everyday, "01/02/2026,-5.00,Phone", correction);

        // Then
        rows.Single().BillId.Should().Be(phone);
    }

    [Theory]
    [InlineData("01/02/2026")]
    [InlineData("02/02/2026")]
    public async Task Given_ATransferAlreadyCountedByTheOtherAccount_When_ANearbyLineIsForTheSameAmount_Then_NeitherIsForTheTransfer(string date)
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, FiveDollars, February, BillFrequency.Monthly, savings, CancellationToken.None);
        var correction = NewEntry(EntryKind.Correction, "Matched the bank", savings) with { Date = February.AddDays(1) };

        // When
        var rows = await PreviewImportAsync(everyday, $"{date},-5.00,Transfer\n03/02/2026,-5.00,Lunch", correction);

        // Then
        rows.Select(row => row.BillId).Should().OnlyContain(billId => billId == null);
    }

    [Fact]
    public async Task Given_ABillDueTheDayAfterATransferThatCannotHappen_When_BothLinesArePreviewed_Then_OnlyTheSecondIsForTheBill()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var groceries = await CreateEnvelopeAsync("Groceries");
        await Bills.AddAsync(Household, "Save", everyday, null, FiveDollars, February, BillFrequency.Monthly, savings, CancellationToken.None);
        var phone = await Bills.AddAsync(Household, "Phone", everyday, groceries, FiveDollars, February.AddDays(1), BillFrequency.Monthly, null, CancellationToken.None);
        var correction = NewEntry(EntryKind.Correction, "Matched the bank", savings) with { Date = February };

        // When
        var rows = await PreviewImportAsync(everyday, "01/02/2026,-5.00,Transfer\n02/02/2026,-5.00,Phone", correction);

        // Then
        rows.OrderBy(row => row.Date).Select(row => row.BillId).Should().Equal(null, phone);
    }

    [Fact]
    public async Task Given_ABillThatSomebodyJustPaid_When_ItsLineIsImported_Then_ItIsRefused()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var bill = new PaidBill(await Bills.AddAsync(Household, "Gym", account, await CreateEnvelopeAsync("Fun"), FiveDollars, February, BillFrequency.Monthly, null, CancellationToken.None), February);
        await Bills.PayAsync(Household, bill.Id, February, FiveDollars, February, CancellationToken.None);

        // When
        var import = () => ImportAsync(account, NewRow(FiveDollarsOut, "GYM") with { Bill = bill });

        // Then
        await import.Should().ThrowAsync<RefusedException>().WithMessage("GYM on 1 Feb: That one was already recorded, skipped or changed.");
    }

    [Theory]
    [InlineData("Everyday", 5)]
    [InlineData("Savings", -5)]
    public async Task Given_ABillPaidFromEveryday_When_MoneyInOrAnotherAccountsLineIsImportedForIt_Then_ItIsRefused(string accountName, int dollars)
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var bill = new PaidBill(await Bills.AddAsync(Household, "Gym", everyday, await CreateEnvelopeAsync("Fun"), FiveDollars, February, BillFrequency.Monthly, null, CancellationToken.None), February);
        var account = string.Equals(accountName, "Everyday", StringComparison.Ordinal) ? everyday : savings;

        // When
        var import = () => ImportAsync(account, NewRow(Money.FromDollars(dollars), "GYM") with { Bill = bill });

        // Then
        await import.Should().ThrowAsync<RefusedException>().WithMessage("GYM on 1 Feb: That one was changed or stopped, or isn't for this line.");
    }

    private static ImportRow NewRow(Money amount, string description) => new(Guid.CreateVersion7(), February, amount, description);
}
