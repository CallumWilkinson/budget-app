using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class InviteTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    private static readonly Answer Refused = new(HttpStatusCode.UnprocessableEntity, "That invite doesn't work any more. Links last a week, and stop when somebody joins. Ask for a new one.");

    [Fact]
    public async Task Given_AnInvite_When_SomebodySignsUpWithIt_Then_TheyShareTheBudget()
    {
        // Given
        using var owner = await SignUpAsync();
        await OpenAccountAsync(owner, "Everyday", 100_00);
        var invite = await InviteAsync(owner);
        using var partner = NewBrowser();

        // When
        await DoAsync(partner, "auth/register", new { email = NewEmail(), password = Password, invite });

        // Then
        (await GetAsync<AccountRow[]>(partner, "accounts")).Should().Equal(new AccountRow("Everyday", 100_00));
    }

    [Fact]
    public async Task Given_AHouseholdOfTwo_When_ItsPeopleAreListed_Then_BothAreThereAndNobodyElse()
    {
        // Given
        var (first, second) = ($"a{NewEmail()}", $"b{NewEmail()}");
        using var owner = await SignUpAsync(first);
        using var stranger = await SignUpAsync();
        using var partner = NewBrowser();
        await DoAsync(partner, "auth/register", new { email = second, password = Password, invite = await InviteAsync(owner) });

        // When
        var people = await GetAsync<string[]>(owner, "household/people");

        // Then
        people.Should().Equal(first, second);
    }

    [Fact]
    public async Task Given_AHouseholdOfTwo_When_EachChangesSomething_Then_TheListSaysWhoDidWhat()
    {
        // Given
        var (first, second) = (NewEmail(), NewEmail());
        using var owner = await SignUpAsync(first);
        using var partner = NewBrowser();
        await DoAsync(partner, "auth/register", new { email = second, password = Password, invite = await InviteAsync(owner) });
        await CreateEnvelopeAsync(owner, "Food");
        await CreateEnvelopeAsync(partner, "Fun");

        // When
        var changes = await GetAsync<ChangeRow[]>(owner, "changes");

        // Then
        changes.Select(change => (change.Text, change.By)).Should().Equal(("Created the envelope Fun", second), ("Created the envelope Food", first));
    }

    [Fact]
    public async Task Given_AChangeFromBeforeNamesWereKept_When_Listed_Then_ItHasNoName()
    {
        // Given
        using var browser = await SignUpAsync();
        await CreateEnvelopeAsync(browser, "Food");
        await ForgetWhoMadeEachChangeAsync();

        // When
        var changes = await GetAsync<ChangeRow[]>(browser, "changes");

        // Then
        changes.Single().By.Should().BeNull();
    }

    [Fact]
    public async Task Given_AnInviteThatWasUsed_When_AnybodyElseUsesIt_Then_ItIsRefused()
    {
        // Given
        using var owner = await SignUpAsync();
        var invite = await InviteAsync(owner);
        using var partner = NewBrowser();
        await DoAsync(partner, "auth/register", new { email = NewEmail(), password = Password, invite });
        using var stranger = NewBrowser();

        // When
        var answer = await SendForAnswerAsync(stranger, "auth/register", new { email = NewEmail(), password = Password, invite });

        // Then
        answer.Should().Be(Refused);
    }

    [Theory]
    [InlineData("")]
    [InlineData("made-up")]
    [InlineData("not even base64 \u2603")]
    public async Task Given_AMadeUpInvite_When_SomebodySignsUpWithIt_Then_ItIsRefused(string invite)
    {
        // Given
        using var stranger = NewBrowser();

        // When
        var answer = await SendForAnswerAsync(stranger, "auth/register", new { email = NewEmail(), password = Password, invite });

        // Then
        answer.Should().Be(Refused);
    }

    [Fact]
    public async Task Given_ARefusedInvite_When_TheSameEmailSignsUpWithoutIt_Then_ItIsStillFree()
    {
        // Given
        var email = NewEmail();
        using var visitor = NewBrowser();
        await SendForStatusAsync(visitor, "auth/register", new { email, password = Password, invite = "made-up" });

        // When
        var status = await SendForStatusAsync(visitor, "auth/register", new { email, password = Password });

        // Then
        status.Should().Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData("household/people")]
    [InlineData("household/invite")]
    public async Task Given_NobodySignedIn_When_TheHouseholdIsAskedFor_Then_ItIsRefused(string path)
    {
        // Given
        using var stranger = NewBrowser();

        // When
        var status = await SendForStatusAsync(stranger, path, new { });

        // Then
        status.Should().Be(HttpStatusCode.Unauthorized);
    }
}
