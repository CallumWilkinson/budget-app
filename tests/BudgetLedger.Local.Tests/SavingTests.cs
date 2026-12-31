using BudgetLedger.Domain.Events;

namespace BudgetLedger.Local.Tests;

public sealed class SavingTests : LocalTestBase
{
    [Fact]
    public async Task Given_WhatWasSaved_When_AnotherAppOpensIt_Then_TheBudgetIsTheSame()
    {
        // Given
        var app = StartApp();
        var examples = await PostAsync(app, "examples", new { });
        var other = StartApp();

        // When
        other.Open(examples.Saved);

        // Then
        (await GetAsync(other, "budget/2026-03")).Should().BeEquivalentTo(await GetAsync(app, "budget/2026-03"));
    }

    [Fact]
    public async Task Given_ABudget_When_ItIsOnlyLookedAt_Then_NothingIsSaved()
    {
        // Given
        var app = StartApp();
        await OpenAccountAsync(app, 100_00);

        // When
        var answer = await GetAsync(app, "accounts");

        // Then
        answer.Saved.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ASavedAccount_When_ItIsReadAsText_Then_ItSaysWhatHappenedAndWhen()
    {
        // Given
        var app = StartApp();

        // When
        var answer = await PostAsync(app, "envelopes", new { name = "Rent" });

        // Then
        string.Join('\n', answer.Saved).Should()
            .Match("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"EnvelopeCreated","event":{"envelopeId":"*","name":"Rent"}}""");
    }

    [Fact]
    public async Task Given_AnAccountFromTheTenth_When_LookingBackToTheNinth_Then_ItIsNotThereYet()
    {
        // Given
        var before = StartApp();
        var saved = await PostAsync(before, "accounts", new { name = "Everyday", openingBalance = 100_00, openedOn = "2026-01-01" });
        var later = StartApp(daysLater: 5);
        later.Open(saved.Saved);

        // When
        var ninth = await GetAsync(later, "history/2026-03-09");

        // Then
        ninth.Body.Should().StartWith("""{"accounts":[],""");
    }

    [Theory]
    [InlineData("My shopping list")]
    [InlineData("null")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"SomethingElse","event":{}}""")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"AccountOpened","event":{"accountId":"b0d9e700-0000-7000-8000-000000000002","name":"Everyday","openingBalance":10000,"openedOn":"2026-01-01","currency":"USD"}}""")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"ExampleStarted","event":{},"undone":true}""")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"BillAdded","event":{"billId":"b0d9e700-0000-7000-8000-000000000003","name":"Rent","accountId":"b0d9e700-0000-7000-8000-000000000002","envelopeId":null,"amount":100,"firstDue":"2026-03-10","every":9}}""")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"EnvelopeCreated","event":{}}""")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"EnvelopeCreated","event":null}""")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"AccountClosed","event":{"accountId":"b0d9e700-0000-7000-8000-000000000002"}}""")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"EnvelopeNoted","event":{"envelopeId":"b0d9e700-0000-7000-8000-000000000002","note":"Lost"}}""")]
    [InlineData("""{"savedAt":"2026-03-10T01:00:00+00:00","type":"EnvelopePinned","event":{"envelopeId":"b0d9e700-0000-7000-8000-000000000002","isPinned":true}}""")]
    public void Given_LinesThatThisAppDidNotWrite_When_TheyAreOpened_Then_TheyAreRefused(string line)
    {
        // Given
        var app = StartApp();

        // When
        var reason = TryToOpen(app, line);

        // Then
        reason.Should().Be("This budget has something this version doesn't know. Update Budget Ledger and try again. If that doesn't help, the file may be damaged.");
    }

    [Fact]
    public async Task Given_ABudget_When_ADamagedOneIsOpened_Then_TheOldOneStays()
    {
        // Given
        var app = StartApp();
        await OpenAccountAsync(app, 100_00);

        // When
        TryToOpen(app, "My shopping list");

        // Then
        (await ListBalancesAsync(app)).Should().Equal(100_00);
    }

    [Fact]
    public void Given_EveryKindOfEvent_When_TheKindsThatCanBeSavedAreListed_Then_NoneIsMissing()
    {
        // Given
        var everyKind = typeof(LedgerEvent).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(LedgerEvent)));

        // When
        var saved = SavedEventJson.Types.Values;

        // Then
        saved.Should().BeEquivalentTo(everyKind);
    }
}
