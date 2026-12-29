using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the API as if visitors from different internet addresses open it over HTTPS.
/// </summary>
/// <param name="factory">The API and database under test.</param>
public abstract class PublicAddressTestBase(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    private const string _addressHeader = "Test-Address";

    private readonly PostgresApiFactory _factory = factory;

    /// <summary>
    /// Starts another copy of the app that uses the same database.
    /// </summary>
    /// <param name="signInsPerMinute">How many sign-ins one address gets.</param>
    /// <returns>The copy.</returns>
    protected WebApplicationFactory<Program> StartApp(int signInsPerMinute = 100) =>
        _factory.WithWebHostBuilder(builder => builder
            .UseSetting("SignInsPerMinute", $"{signInsPerMinute}")
            .ConfigureTestServices(services => services.AddSingleton<IStartupFilter, VisitorAddresses>()));

    protected static HttpClient VisitFrom(string address, WebApplicationFactory<Program> app)
    {
        var browser = app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, BaseAddress = new Uri("https://localhost") });
        browser.DefaultRequestHeaders.Add(_addressHeader, address);

        return browser;
    }

    protected static void ClaimToBeAt(HttpClient browser, string address) =>
        browser.DefaultRequestHeaders.Add("X-Forwarded-For", address);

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

    /// <summary>
    /// The test server has no network, so this gives each request the address that its visitor should have.
    /// </summary>
    private sealed class VisitorAddresses : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers[_addressHeader].Single()!);

                return following(context);
            });
            next(app);
        };
    }

    protected sealed record BrowserRules(string Content, string ContentType, string Referrer);
}
