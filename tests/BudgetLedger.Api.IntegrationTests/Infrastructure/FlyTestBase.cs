using Microsoft.AspNetCore.Mvc.Testing;

namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the API as it runs on Fly.io, where a proxy passes on each visitor's address.
/// </summary>
/// <param name="factory">The API and database under test.</param>
public abstract class FlyTestBase(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    private readonly PostgresApiFactory _factory = factory;

    /// <summary>
    /// Starts another copy of the app that uses the same database.
    /// </summary>
    /// <param name="signInsPerMinute">How many sign-ins one address gets.</param>
    /// <returns>The copy.</returns>
    protected WebApplicationFactory<Program> StartOnFly(int signInsPerMinute = 100) =>
        _factory.WithWebHostBuilder(builder => builder
            .UseSetting("FLY_APP_NAME", "budget")
            .UseSetting("SignInsPerMinute", $"{signInsPerMinute}"));

    protected WebApplicationFactory<Program> StartElsewhere(int signInsPerMinute) =>
        _factory.WithWebHostBuilder(builder => builder.UseSetting("SignInsPerMinute", $"{signInsPerMinute}"));

    protected static HttpClient VisitFrom(string address, WebApplicationFactory<Program> app)
    {
        var browser = app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        browser.DefaultRequestHeaders.Add("Fly-Client-IP", address);
        browser.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");

        return browser;
    }

    protected static async Task<string> SignUpForCookieAsync(HttpClient browser)
    {
        using var response = await SendAsync(browser, "auth/register", new { email = NewEmail(), password = Password });
        response.EnsureSuccessStatusCode();

        return response.Headers.GetValues("Set-Cookie").Single();
    }

    protected static void UseCookie(HttpClient browser, string cookie) =>
        browser.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);

    protected static Task<Answer> TryToSignInAsync(HttpClient browser) =>
        SendForAnswerAsync(browser, "auth/login", new { email = NewEmail(), password = Password });

    protected static async Task<BrowserRules> GetBrowserRulesAsync(HttpClient browser)
    {
        using var response = await browser.GetAsync(new Uri("/api/info", UriKind.Relative));

        return new BrowserRules(HeaderOf(response, "Content-Security-Policy"), HeaderOf(response, "X-Content-Type-Options"), HeaderOf(response, "Referrer-Policy"));
    }

    private static string HeaderOf(HttpResponseMessage response, string name) => string.Join(',', response.Headers.GetValues(name));

    protected sealed record BrowserRules(string Content, string ContentType, string Referrer);
}
