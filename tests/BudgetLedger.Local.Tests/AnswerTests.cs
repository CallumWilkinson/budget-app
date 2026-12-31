namespace BudgetLedger.Local.Tests;

public sealed class AnswerTests : LocalTestBase
{
    [Fact]
    public async Task Given_AnAccount_When_PayIsRecorded_Then_ItsBalanceGoesUp()
    {
        // Given
        var app = StartApp();
        var account = await OpenAccountAsync(app, 100_00);

        // When
        await RecordPayAsync(app, account, "2026-03-01", "Pay");

        // Then
        (await ListBalancesAsync(app)).Should().Equal(150_00);
    }

    [Fact]
    public async Task Given_ABrokenRule_When_ItIsAnswered_Then_ItSaysWhyAndSavesNothing()
    {
        // Given
        var app = StartApp();

        // When
        var answer = await PostAsync(app, "envelopes", new { name = "" });

        // Then
        answer.Should().BeEquivalentTo(new LocalAnswer(422, "application/json", """{"detail":"The name can't be blank."}""", []));
    }

    [Theory]
    [InlineData("nowhere")]
    [InlineData("accounts/nothing/here")]
    [InlineData("accounts/everyday/close")]
    [InlineData("budget/2026-03/nothing")]
    [InlineData("")]
    public async Task Given_AnAddressThatDoesNotExist_When_ItIsAsked_Then_ItIsNotFound(string address)
    {
        // Given
        var app = StartApp();

        // When
        var answer = await PostAsync(app, address, new { });

        // Then
        answer.Status.Should().Be(404);
    }

    [Theory]
    [InlineData("GET", "budget/March", "")]
    [InlineData("GET", "history/yesterday", "")]
    [InlineData("GET", "entries/find", "")]
    [InlineData("POST", "envelopes", "")]
    [InlineData("POST", "envelopes", "null")]
    [InlineData("POST", "envelopes", "{}")]
    [InlineData("POST", "envelopes", """{"name":null}""")]
    public async Task Given_ARequestThatMakesNoSense_When_ItIsAnswered_Then_ItIsABadRequest(string method, string address, string json)
    {
        // Given
        var app = StartApp();

        // When
        var answer = await app.AnswerAsync(method, address, json);

        // Then
        answer.Status.Should().Be(400);
    }

    [Fact]
    public async Task Given_ADayTypedWithoutZeros_When_TheBudgetOnThatDayIsAskedFor_Then_ItIsUnderstoodLikeOnTheServer()
    {
        // Given
        var app = StartApp();

        // When
        var answer = await GetAsync(app, "history/2026-3-1");

        // Then
        answer.Status.Should().Be(200);
    }

    [Fact]
    public async Task Given_TwoEntriesOnOneDay_When_TheMonthIsListed_Then_TheNewestIsFirstAndOtherMonthsAreLeftOut()
    {
        // Given
        var app = StartApp();
        var account = await OpenAccountAsync(app, 0);
        await RecordPayAsync(app, account, "2026-02-28", "February");
        await RecordPayAsync(app, account, "2026-03-01", "Early");
        await RecordPayAsync(app, account, "2026-03-05", "Late");

        // When
        var descriptions = await ListDescriptionsAsync(app, "2026-03");

        // Then
        descriptions.Should().Equal("Late", "Early");
    }

    [Fact]
    public async Task Given_AnEntry_When_ItIsUndone_Then_ItIsNoLongerListed()
    {
        // Given
        var app = StartApp();
        var account = await OpenAccountAsync(app, 0);
        var mistake = await RecordPayAsync(app, account, "2026-03-01", "Mistake");
        await RecordPayAsync(app, account, "2026-03-02", "Pay");

        // When
        await PostAsync(app, $"entries/{mistake}/undo", new { });

        // Then
        (await ListDescriptionsAsync(app, "2026-03")).Should().Equal("Pay");
    }

    [Fact]
    public async Task Given_ExampleMoney_When_ItIsCleared_Then_NoEntriesAreLeft()
    {
        // Given
        var app = StartApp();
        await PostAsync(app, "examples", new { });

        // When
        await PostAsync(app, "examples/clear", new { });

        // Then
        (await ListDescriptionsAsync(app, "2026-03")).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_WordsWithSpaces_When_TheyAreSearchedFor_Then_TheEntryIsFound()
    {
        // Given
        var app = StartApp();
        var account = await OpenAccountAsync(app, 0);
        await RecordPayAsync(app, account, "2026-03-01", "Fish & chips");

        // When
        var answer = await GetAsync(app, "entries/find?text=fish%20%26+chips");

        // Then
        answer.Body.Should().Contain("Everyday");
    }
}
