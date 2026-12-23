using BudgetLedger.Application.Accounts;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

public sealed class AccountCommandTests : ApplicationTestBase
{
    [Fact]
    public async Task Given_MorningInMelbourne_When_AccountIsOpenedWithTodaysLocalDate_Then_ItIsNotInTheFuture()
    {
        // Given
        var stillYesterdayInUtc = FirstOfMarch;

        // When
        var id = await Accounts.OpenAsync(Household, "Everyday", new Money(5), stillYesterdayInUtc, CancellationToken.None);

        // Then
        SavedEvents.Should().Equal(new AccountOpened(id, "Everyday", new Money(5), FirstOfMarch));
    }

    [Fact]
    public async Task Given_TomorrowsDate_When_AccountIsOpened_Then_ItIsRefused()
    {
        // Given
        var tomorrow = FirstOfMarch.AddDays(1);

        // When
        var open = () => Accounts.OpenAsync(Household, "Everyday", new Money(5), tomorrow, CancellationToken.None);

        // Then
        await open.Should().ThrowAsync<RefusedException>().WithMessage("The date can't be in the future.");
    }

    [Fact]
    public async Task Given_AnAccount_When_RenamedAndClosed_Then_BothAreSaved()
    {
        // Given
        var id = await OpenAccountAsync("Everyday", 0m);

        // When
        await Accounts.RenameAsync(Household, id, "Bills", CancellationToken.None);
        await Accounts.CloseAsync(Household, id, CancellationToken.None);

        // Then
        SavedEvents.Skip(1).Should().Equal(new AccountRenamed(id, "Bills"), new AccountClosed(id));
    }

    [Fact]
    public async Task Given_AnAccount_When_TheBankSaysLess_Then_TheDifferenceIsSavedToday()
    {
        // Given
        var id = await OpenAccountAsync("Everyday", 20m);

        // When
        await Accounts.CorrectBalanceAsync(Household, id, new Money(15_00), CancellationToken.None);

        // Then
        SavedEvents[^1].Should().BeEquivalentTo(new { AccountId = id, Change = new Money(-5_00), Date = FirstOfMarch });
    }

    [Fact]
    public async Task Given_OpenAndClosedAccounts_When_Listed_Then_OnlyOpenOnesShowWithTheirBalance()
    {
        // Given
        var open = await OpenAccountAsync("Everyday", 12.50m);
        var closed = await OpenAccountAsync("Old", 0m);
        await Accounts.CloseAsync(Household, closed, CancellationToken.None);

        // When
        var accounts = await ListAccountsAsync();

        // Then
        accounts.Should().Equal(new AccountSummary(open, "Everyday", OpeningDay, Money.FromDollars(12.50m)));
    }
}
