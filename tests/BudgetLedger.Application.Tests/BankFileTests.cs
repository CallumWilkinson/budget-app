using BudgetLedger.Application.BankImports;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

public sealed class BankFileTests
{
    private static readonly DateOnly FifthOfMarch = new(2026, 3, 5);

    [Fact]
    public void Given_AFileWithoutColumnNames_When_Read_Then_TheDateAmountAndDescriptionAreFoundByHowTheyLook()
    {
        // Given
        const string Csv = """
            05/03/2026,"-1,234.56","WOOLWORTHS, RICHMOND","+1000.00"
            5/3/2026,"+20.00","Interest","+1020.00"
            """;

        // When
        var rows = BankFile.Read(Csv);

        // Then
        rows.Should().Equal(
            new BankRow(FifthOfMarch, Money.FromDollars(-1234.56m), "WOOLWORTHS, RICHMOND"),
            new BankRow(FifthOfMarch, Money.FromDollars(20m), "Interest"));
    }

    [Fact]
    public void Given_SeparateDebitAndCreditColumns_When_Read_Then_DebitsAreMoneyOut()
    {
        // Given
        const string Csv = """
            Bank Account,Date,Narrative,Debit Amount,Credit Amount,Balance
            123,05/03/2026,Aldi,12.50,,100.00
            123,05/03/2026,Pay,,2000.00,2100.00
            123,05/03/2026,Rent,-300.00,,1800.00
            """;

        // When
        var rows = BankFile.Read(Csv);

        // Then
        rows.Should().Equal(
            new BankRow(FifthOfMarch, Money.FromDollars(-12.50m), "Aldi"),
            new BankRow(FifthOfMarch, Money.FromDollars(2000m), "Pay"),
            new BankRow(FifthOfMarch, Money.FromDollars(-300m), "Rent"));
    }

    [Fact]
    public void Given_OneColumnForDebitsAndCredits_When_Read_Then_ItsMinusesAreMoneyOut()
    {
        // Given
        const string Csv = """
            Date,Narration,Debit/Credit
            05/03/2026,Aldi,-12.50
            05/03/2026,Pay,2000.00
            """;

        // When
        var rows = BankFile.Read(Csv);

        // Then
        rows.Should().Equal(
            new BankRow(FifthOfMarch, Money.FromDollars(-12.50m), "Aldi"),
            new BankRow(FifthOfMarch, Money.FromDollars(2000m), "Pay"));
    }

    [Fact]
    public void Given_AnAccountNumberBeforeTheDate_When_Read_Then_ItIsNotTakenForTheAmount()
    {
        // Given
        const string Csv = "12345678,05/03/2026,Aldi,-12.50,100.00";

        // When
        var rows = BankFile.Read(Csv);

        // Then
        rows.Should().Equal(new BankRow(FifthOfMarch, Money.FromDollars(-12.50m), "Aldi"));
    }

    [Fact]
    public void Given_NamedColumnsInAnyOrder_When_Read_Then_TheyAreFoundByName()
    {
        // Given
        const string Csv = """
            Transaction Details,Balance,AMOUNT,Transaction Date
            Aldi,$87.50,-$12.50,2026-03-05
            """;

        // When
        var rows = BankFile.Read(Csv);

        // Then
        rows.Should().Equal(new BankRow(FifthOfMarch, Money.FromDollars(-12.50m), "Aldi"));
    }

    [Theory]
    [InlineData("Date,Description,Amount\n05/03/2026,Aldi,$-12.50\n05/03/2026,Pay,$2000.00")]
    [InlineData("Date,Description,Amount\n05/03/2026,Aldi,$ (12.50)\n05/03/2026,Pay,$2000.00")]
    [InlineData("05/03/2026,$-12.50,Aldi\n05/03/2026,$2000.00,Pay")]
    public void Given_AmountsWithTheMinusAfterTheDollarSign_When_Read_Then_TheyAreMoneyOut(string csv)
    {
        // Given
        var file = csv;

        // When
        var rows = BankFile.Read(file);

        // Then
        rows.Should().Equal(
            new BankRow(FifthOfMarch, Money.FromDollars(-12.50m), "Aldi"),
            new BankRow(FifthOfMarch, Money.FromDollars(2000m), "Pay"));
    }

    [Theory]
    [InlineData("05/03/2026")]
    [InlineData("5/3/26")]
    [InlineData("2026-03-05")]
    [InlineData("05-03-2026")]
    [InlineData("05 Mar 2026")]
    [InlineData("5 Mar 26")]
    [InlineData("05-Mar-2026")]
    [InlineData("05-Mar-26")]
    [InlineData("20260305")]
    public void Given_AWayOfWritingTheFifthOfMarch_When_Read_Then_ItIsUnderstood(string date)
    {
        // Given
        var csv = $"{date},-1.00,Aldi";

        // When
        var rows = BankFile.Read(csv);

        // Then
        rows.Should().Equal(new BankRow(FifthOfMarch, Money.FromDollars(-1m), "Aldi"));
    }

    [Theory]
    [InlineData("05/03/2026,12.50,Aldi\n05/03/2026,-40.00,Payment")]
    [InlineData("05/03/2026,12.50,Aldi\n05/03/2026,(40.00),Payment")]
    [InlineData("Date,Description,Debit,Credit\n05/03/2026,Aldi,12.50,\n05/03/2026,Payment,,40.00")]
    public void Given_ACardFileThatShowsMoneyOutWithoutAMinus_When_ReadThatWay_Then_SpendingIsMoneyOut(string csv)
    {
        // Given
        const bool MoneyOutIsPlus = true;

        // When
        var rows = BankFile.Read(csv, MoneyOutIsPlus);

        // Then
        rows.Should().Equal(
            new BankRow(FifthOfMarch, Money.FromDollars(-12.50m), "Aldi"),
            new BankRow(FifthOfMarch, Money.FromDollars(40m), "Payment"));
    }

    [Fact]
    public void Given_OnlySpendingWithoutSigns_When_ReadAsMoneyOutWithoutAMinus_Then_ItIsMoneyOut()
    {
        // Given
        const string Csv = "05/03/2026,12.50,Aldi";

        // When
        var rows = BankFile.Read(Csv, moneyOutIsPlus: true);

        // Then
        rows.Should().Equal(new BankRow(FifthOfMarch, Money.FromDollars(-12.50m), "Aldi"));
    }

    [Fact]
    public void Given_UntidyDescriptions_When_Read_Then_SpacesAreTidiedAndLongOnesAreCut()
    {
        // Given
        var csv = $"05/03/2026,-1.00,\"ALDI   STORES \t 12\"\n05/03/2026,-1.00,{new string('x', 201)}";

        // When
        var descriptions = BankFile.Read(csv).Select(row => row.Description);

        // Then
        descriptions.Should().Equal("ALDI STORES 12", new string('x', 200));
    }

    [Fact]
    public void Given_LinesThatMoveNoMoney_When_Read_Then_TheyAreLeftOut()
    {
        // Given
        const string Csv = "05/03/2026,0.00,Rate change\n\n05/03/2026,-1.00,Aldi";

        // When
        var rows = BankFile.Read(Csv);

        // Then
        rows.Should().Equal(new BankRow(FifthOfMarch, Money.FromDollars(-1m), "Aldi"));
    }

    [Theory]
    [InlineData("Date,Description,Amount\n,,\n05/03/2026,Aldi,-1.00\n,,\n")]
    [InlineData(",,,\nDate,Description,Amount,\n05/03/2026,Aldi,-1.00,")]
    [InlineData("\"\",\"\",\" \"\n05/03/2026,-1.00,Aldi")]
    public void Given_EmptyRowsFromASpreadsheet_When_Read_Then_TheyAreLeftOut(string csv)
    {
        // Given
        var file = csv;

        // When
        var rows = BankFile.Read(file);

        // Then
        rows.Should().Equal(new BankRow(FifthOfMarch, Money.FromDollars(-1m), "Aldi"));
    }

    [Theory]
    [InlineData("", "That file is empty.")]
    [InlineData("Name,Phone\nAunty,123", "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.")]
    [InlineData("Date,Description,Debit Amount\n05/03/2026,Aldi,1.00", "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.")]
    [InlineData("Amount,Description\n1.00,Aldi", "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.")]
    [InlineData("Date,Amount\n05/03/2026,1.00", "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.")]
    [InlineData("05/03/2026,Aldi", "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.")]
    [InlineData("05/03/2026,-1.00", "That doesn't look like a bank's CSV file. It needs a date, an amount and a description.")]
    [InlineData("Date,Amount,Description", "That file has no transactions in it.")]
    [InlineData("Date,Amount,Description,Type\n05/03/2026,4.50,Aldi,DR", "None of the amounts in that file has a plus or minus, so it isn't clear which are money out.")]
    [InlineData("05/03/2026,4.50,Aldi", "None of the amounts in that file has a plus or minus, so it isn't clear which are money out.")]
    [InlineData("05/03/2026,Aldi,4.50,,100.00", "None of the amounts in that file has a plus or minus, so it isn't clear which are money out.")]
    [InlineData("05/03/2026,123456,Aldi,-4.50", "None of the amounts in that file has a plus or minus, so it isn't clear which are money out.")]
    [InlineData("05/03/2026,4.50,Aldi,-100.00", "None of the amounts in that file has a plus or minus, so it isn't clear which are money out.")]
    [InlineData("05/03/2026,Aldi,-4.50,0.00,100.00", "It isn't clear which column of that file has the amounts. It needs a first line that names its columns, such as Date, Description, Debit, Credit.")]
    [InlineData("Date,Description,Credit Card,Debit,Credit\n05/03/2026,Aldi,1234,4.50,", "It isn't clear which column of that file has the amounts.")]
    [InlineData("Date,Description,Amount,Foreign Amount\n05/03/2026,Aldi,-4.50,3.00", "It isn't clear which column of that file has the amounts.")]
    [InlineData("Date,Description,Debit,Withdrawal,Credit\n05/03/2026,Aldi,4.50,,", "It isn't clear which column of that file has the amounts.")]
    [InlineData("05/03/2026,-1.00,Aldi\n31/02/2026,-1.00,Aldi", "This line of the file can't be read: 31/02/2026,-1.00,Aldi")]
    [InlineData("05/03/2026,-1.00,Aldi\n05/03/2026,lots,Aldi", "This line of the file can't be read: 05/03/2026,lots,Aldi")]
    [InlineData("05/03/2026,-1.00,Aldi\n05/03/2026,-1.005,Aldi", "This line of the file can't be read: 05/03/2026,-1.005,Aldi")]
    [InlineData("05/03/2026,-1.00,Aldi\n05/03/2026,1000000000.01,Aldi", "This line of the file can't be read: 05/03/2026,1000000000.01,Aldi")]
    [InlineData("05/03/2026,-1.00,Aldi\n05/03/2026", "This line of the file can't be read: 05/03/2026")]
    [InlineData("Date,Details,Debit,Credit\n05/03/2026,Aldi,lots,", "This line of the file can't be read: 05/03/2026,Aldi,lots,")]
    [InlineData("Date,Details,Debit,Credit\n05/03/2026,Aldi,,lots", "This line of the file can't be read: 05/03/2026,Aldi,,lots")]
    [InlineData("Date,Details,Debit,Credit\n05/03/2026,Aldi,4.50,3.00", "This line of the file can't be read: 05/03/2026,Aldi,4.50,3.00")]
    [InlineData("Date,Details,Debit,Credit\n05/03/2026,Aldi,,-3.00", "This line of the file can't be read: 05/03/2026,Aldi,,-3.00")]
    [InlineData("Date,Details,Cheque,Debit,Credit\n05/03/2026,Aldi,4.50,,", "This line of the file can't be read: 05/03/2026,Aldi,4.50,,")]
    [InlineData("05/03/2026,-1.00,\"Al\"di", "This line of the file can't be read: 05/03/2026,-1.00,\"Al\"di")]
    public void Given_AFileThatIsNotUsable_When_Read_Then_ItSaysWhy(string csv, string reason)
    {
        // Given
        var file = csv;

        // When
        var read = () => BankFile.Read(file);

        // Then
        read.Should().Throw<RefusedException>().WithMessage(reason);
    }

    [Fact]
    public void Given_ExactlyAsManyLinesAsAllowed_When_Read_Then_AllAreReturned()
    {
        // Given
        var csv = "Date,Amount,Description\n" + string.Join('\n', Enumerable.Repeat("05/03/2026,-1.00,Aldi", 2000));

        // When
        var rows = BankFile.Read(csv);

        // Then
        rows.Should().HaveCount(2000);
    }

    [Fact]
    public void Given_AHugeFileWithAMissingQuote_When_Read_Then_ItIsRefusedWithoutReadingItAll()
    {
        // Given
        var csv = "05/03/2026,-1.00,\"Aldi\n" + string.Concat(Enumerable.Repeat("05/03/2026,-1.00,Aldi\n", 4000));

        // When
        var read = () => BankFile.Read(csv);

        // Then
        read.Should().Throw<RefusedException>().WithMessage("That file is too big. Download up to 2000 transactions at a time from your bank.");
    }

    [Fact]
    public void Given_HundredsOfColumns_When_Read_Then_ItIsRefused()
    {
        // Given
        var csv = "05/03/2026,-1.00,Aldi" + new string(',', 98);

        // When
        var read = () => BankFile.Read(csv);

        // Then
        read.Should().Throw<RefusedException>().WithMessage("That file has too many columns to be from a bank.");
    }

    [Fact]
    public void Given_AnEndlessLine_When_Read_Then_ItIsRefused()
    {
        // Given
        var csv = $"05/03/2026,-1.00,{new string('x', 1_000_000)}";

        // When
        var read = () => BankFile.Read(csv);

        // Then
        read.Should().Throw<RefusedException>().WithMessage("That file is too big. Download up to 2000 transactions at a time from your bank.");
    }

    [Fact]
    public void Given_TooManyLines_When_Read_Then_ItAsksForAShorterPeriod()
    {
        // Given
        var csv = string.Join('\n', Enumerable.Repeat("05/03/2026,-1.00,Aldi", 2001));

        // When
        var read = () => BankFile.Read(csv);

        // Then
        read.Should().Throw<RefusedException>().WithMessage("That file is too big. Download up to 2000 transactions at a time from your bank.");
    }
}
