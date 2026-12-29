using System.Net;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

public sealed class PublicAddressTests(PostgresApiFactory factory) : PublicAddressTestBase(factory)
{
    [Fact]
    public async Task Given_AnAddressThatUsedItsTries_When_ItSignsInAgain_Then_ItIsToldToWait()
    {
        // Given
        await using var app = StartApp(signInsPerMinute: 2);
        using var visitor = VisitFrom("203.0.113.1", app);
        await TryToSignInAsync(visitor);
        await TryToSignInAsync(visitor);

        // When
        var answer = await TryToSignInAsync(visitor);

        // Then
        answer.Should().Be(new Answer(HttpStatusCode.TooManyRequests, "Too many tries. Wait a minute and try again."));
    }

    [Theory]
    [InlineData("203.0.113.1", "203.0.113.2")]
    [InlineData("2001:db8:0:1::1", "2001:db8:0:2::1")]
    public async Task Given_AnAddressThatUsedItsTries_When_AnotherHomeSignsIn_Then_ItIsNotHeldUp(string first, string second)
    {
        // Given
        await using var app = StartApp(signInsPerMinute: 1);
        using var visitor = VisitFrom(first, app);
        await TryToSignInAsync(visitor);
        using var another = VisitFrom(second, app);

        // When
        var answer = await TryToSignInAsync(another);

        // Then
        answer.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("2001:db8:0:1::1", "2001:db8:0:1:ffff::2")]
    [InlineData("203.0.113.1", "::ffff:203.0.113.1")]
    public async Task Given_AnAddressThatUsedItsTries_When_TheSameHomeUsesAnotherForm_Then_ItIsToldToWait(string first, string second)
    {
        // Given
        await using var app = StartApp(signInsPerMinute: 1);
        using var visitor = VisitFrom(first, app);
        await TryToSignInAsync(visitor);
        using var sameHome = VisitFrom(second, app);

        // When
        var answer = await TryToSignInAsync(sameHome);

        // Then
        answer.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Given_AnAddressThatUsedItsTries_When_TheVisitorInventsAnother_Then_ItIsNotBelieved()
    {
        // Given
        await using var app = StartApp(signInsPerMinute: 1);
        using var visitor = VisitFrom("203.0.113.1", app);
        await TryToSignInAsync(visitor);
        using var sameVisitor = VisitFrom("203.0.113.1", app);
        ClaimToBeAt(sameVisitor, "203.0.113.2");

        // When
        var answer = await TryToSignInAsync(sameVisitor);

        // Then
        answer.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Given_AnHttpsVisitor_When_TheySignUp_Then_TheirCookieIsOnlySentOverHttps()
    {
        // Given
        await using var app = StartApp();
        using var visitor = VisitFrom("203.0.113.1", app);

        // When
        var cookie = await SignUpForCookieAsync(visitor);

        // Then
        cookie.Should().Contain("; secure;");
    }

    [Fact]
    public async Task Given_ASignedInVisitor_When_TheAppMovesToAnotherMachine_Then_TheyAreStillSignedIn()
    {
        // Given
        await using var oldMachine = StartApp();
        using var before = VisitFrom("203.0.113.1", oldMachine);
        var cookie = await SignUpForCookieAsync(before);
        await using var newMachine = StartApp();
        using var after = VisitFrom("203.0.113.1", newMachine);

        // When
        UseCookie(after, cookie);

        // Then
        (await GetStatusAsync(after, "auth/me")).Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Given_ASignedInVisitor_When_TheyAskTheApiForSomethingUnknown_Then_ItIsNotFound()
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var status = await GetStatusAsync(browser, "nothing-here");

        // Then
        status.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Given_AnyVisitor_When_TheAppAnswers_Then_BrowsersAreToldToBeStrict()
    {
        // Given
        await using var app = StartApp();
        using var visitor = VisitFrom("203.0.113.1", app);

        // When
        var rules = await GetBrowserRulesAsync(visitor);

        // Then
        rules.Should().Be(new BrowserRules("default-src 'self'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'", "nosniff", "no-referrer"));
    }
}
