using BudgetLedger.Application.Bills;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

public sealed class BillCommandTests : ApplicationTestBase
{
    [Fact]
    public async Task Given_ANewBill_When_BillsAreListed_Then_ItShowsWhereItIsPaidFrom()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 1000m);
        var envelope = await CreateEnvelopeAsync("Home");
        var id = await Bills.AddAsync(Household, "Rent", account, envelope, Money.FromDollars(500m), February, BillFrequency.Monthly, null, CancellationToken.None);

        // When
        var bills = await ListBillsAsync();

        // Then
        bills.Should().Equal(new BillSummary(id, "Rent", Money.FromDollars(500m), February, BillFrequency.Monthly, Money.FromDollars(1_000m), "Everyday", "Home", account, envelope, null, null));
    }

    [Fact]
    public async Task Given_RegularPay_When_Listed_Then_ItHasNoEnvelope()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 0m);
        var id = await Bills.AddAsync(Household, "Pay", account, null, Money.FromDollars(900m), FirstOfMarch, BillFrequency.Fortnightly, null, CancellationToken.None);

        // When
        var bills = await ListBillsAsync();

        // Then
        bills.Should().Equal(new BillSummary(id, "Pay", Money.FromDollars(900m), FirstOfMarch, BillFrequency.Fortnightly, Money.FromDollars(2_700m), "Everyday", null, account, null, null, null));
    }

    [Fact]
    public async Task Given_ARegularTransfer_When_Listed_Then_ItShowsBothAccounts()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 0m);
        var savings = await OpenAccountAsync("Savings", 0m);
        var id = await Bills.AddAsync(Household, "Save", everyday, null, Money.FromDollars(200m), FirstOfMarch, BillFrequency.Monthly, savings, CancellationToken.None);

        // When
        var bills = await ListBillsAsync();

        // Then
        bills.Should().Equal(new BillSummary(id, "Save", Money.FromDollars(200m), FirstOfMarch, BillFrequency.Monthly, Money.FromDollars(200m), "Everyday", null, everyday, null, "Savings", savings));
    }

    [Fact]
    public async Task Given_ABill_When_ItIsPaidToday_Then_TheMoneyIsSpent()
    {
        // Given
        var id = await AddRentAsync();

        // When
        await Bills.PayAsync(Household, id, February, Money.FromDollars(510m), FirstOfMarch, CancellationToken.None);

        // Then
        (await ListAccountsAsync()).Single().Balance.Should().Be(Money.FromDollars(490m));
    }

    [Fact]
    public async Task Given_ABill_When_ItIsChanged_Then_TheListShowsIt()
    {
        // Given
        var id = await AddRentAsync();
        var rent = (await ListBillsAsync()).Single();

        // When
        await Bills.ChangeAsync(Household, new Bill(id, "Rent", rent.AccountId, rent.EnvelopeId, Money.FromDollars(550m), FirstOfMarch, BillFrequency.Weekly), February, CancellationToken.None);

        // Then
        (await ListBillsAsync()).Should().Equal(rent with { Amount = Money.FromDollars(550m), Due = FirstOfMarch, Every = BillFrequency.Weekly, LeftThisMonth = Money.FromDollars(2_750m) });
    }

    [Fact]
    public async Task Given_ABill_When_ItIsSkipped_Then_ItIsDueNextMonth()
    {
        // Given
        var id = await AddRentAsync();

        // When
        await Bills.SkipAsync(Household, id, February, CancellationToken.None);

        // Then
        (await ListBillsAsync()).Single().Due.Should().Be(FirstOfMarch);
    }

    [Fact]
    public async Task Given_ABill_When_ItIsStopped_Then_ItIsNotListed()
    {
        // Given
        var id = await AddRentAsync();

        // When
        await Bills.StopAsync(Household, id, CancellationToken.None);

        // Then
        (await ListBillsAsync()).Should().BeEmpty();
    }

    /// <summary>Adds rent of $500 a month, first due on 1 February, for a household with $1,000.</summary>
    private async Task<Guid> AddRentAsync()
    {
        var account = await OpenAccountAsync("Everyday", 1000m);
        var envelope = await CreateEnvelopeAsync("Home");

        return await Bills.AddAsync(Household, "Rent", account, envelope, Money.FromDollars(500m), February, BillFrequency.Monthly, null, CancellationToken.None);
    }
}
