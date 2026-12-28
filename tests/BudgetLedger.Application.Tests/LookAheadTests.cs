using BudgetLedger.Application.Bills;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Tests;

public sealed class LookAheadTests : ApplicationTestBase
{
    [Fact]
    public async Task Given_ALateBillAndPayOnTheSameDays_When_LookingAhead_Then_EachBillComesOffBeforeThePay()
    {
        // Given
        var account = await OpenAccountAsync("Everyday", 100m);
        await AddAsync("Rent", account, 80m, February, await CreateEnvelopeAsync("Home"));
        await AddAsync("Pay", account, 50m, FirstOfMarch);

        // When
        var ahead = await LookAheadAsync();

        // Then
        ahead.Single().ComingUp.Should().Equal(
            new ComingUp(FirstOfMarch, "Rent", Money.FromDollars(-80m), Money.FromDollars(20m)),
            new ComingUp(FirstOfMarch, "Rent", Money.FromDollars(-80m), Money.FromDollars(-60m)),
            new ComingUp(FirstOfMarch, "Pay", Money.FromDollars(50m), Money.FromDollars(-10m)),
            new ComingUp(new DateOnly(2026, 4, 1), "Rent", Money.FromDollars(-80m), Money.FromDollars(-90m)),
            new ComingUp(new DateOnly(2026, 4, 1), "Pay", Money.FromDollars(50m), Money.FromDollars(-40m)),
            new ComingUp(new DateOnly(2026, 5, 1), "Rent", Money.FromDollars(-80m), Money.FromDollars(-120m)),
            new ComingUp(new DateOnly(2026, 5, 1), "Pay", Money.FromDollars(50m), Money.FromDollars(-70m)));
    }

    [Fact]
    public async Task Given_ARegularTransfer_When_LookingAhead_Then_ItLeavesOneAccountForTheOther()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 100m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, Money.FromDollars(30m), FirstOfMarch, BillFrequency.Yearly, savings, CancellationToken.None);

        // When
        var ahead = await LookAheadAsync();

        // Then
        ahead.Select(account => (account.Name, account.ComingUp.Single())).Should().Equal(
            ("Everyday", new ComingUp(FirstOfMarch, "Save", Money.FromDollars(-30m), Money.FromDollars(70m))),
            ("Savings", new ComingUp(FirstOfMarch, "Save", Money.FromDollars(30m), Money.FromDollars(30m))));
    }

    [Fact]
    public async Task Given_ATransferToAnAccountThatWasClosed_When_LookingAhead_Then_ItIsLeftOut()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 100m);
        var savings = await OpenAccountAsync("Savings", 0m);
        await Bills.AddAsync(Household, "Save", everyday, null, Money.FromDollars(30m), FirstOfMarch, BillFrequency.Monthly, savings, CancellationToken.None);
        await Accounts.CloseAsync(Household, savings, CancellationToken.None);

        // When
        var ahead = await LookAheadAsync();

        // Then
        ahead.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_SeveralAccounts_When_LookingAhead_Then_OnlyOpenOnesWithSomethingDueShow()
    {
        // Given
        var everyday = await OpenAccountAsync("Everyday", 100m);
        var old = await OpenAccountAsync("Old", 0m);
        var later = await OpenAccountAsync("Later", 0m);
        await OpenAccountAsync("Savings", 0m);
        await AddAsync("Pay", everyday, 50m, FirstOfMarch);
        await AddAsync("Interest", old, 1m, FirstOfMarch);
        await AddAsync("Bonus", later, 1m, new DateOnly(2026, 5, 2));
        await Accounts.CloseAsync(Household, old, CancellationToken.None);

        // When
        var ahead = await LookAheadAsync();

        // Then
        ahead.Select(account => (account.Id, account.Name, account.Balance)).Should().Equal((everyday, "Everyday", Money.FromDollars(100m)));
    }

    private Task<Guid> AddAsync(string name, Guid account, decimal amount, DateOnly due, Guid? envelope = null) =>
        Bills.AddAsync(Household, name, account, envelope, Money.FromDollars(amount), due, BillFrequency.Monthly, null, CancellationToken.None);
}
