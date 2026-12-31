using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Signs up households and talks to the API the way the web app does. Every amount is in cents.
/// </summary>
/// <param name="factory">The API under test.</param>
public abstract class HouseholdTestBase(PostgresApiFactory factory) : ApiTestBase<PostgresApiFactory>(factory)
{
    protected const string Password = "correct horse battery";

    protected static readonly DateOnly OpeningDay = new(2026, 1, 1);

    private readonly PostgresApiFactory _factory = factory;

    protected static DateOnly TodayInMelbourne() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "Australia/Melbourne").DateTime);

    protected static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    /// <summary>Makes every event look like one from before the app kept who made each change.</summary>
    protected async Task ForgetWhoMadeEachChangeAsync()
    {
        await using var command = _factory.Services.GetRequiredService<NpgsqlDataSource>().CreateCommand("UPDATE mt_events SET user_name = NULL");
        await command.ExecuteNonQueryAsync();
    }

    protected HttpClient NewBrowser() => _factory.CreateClient();

    protected async Task<HttpClient> SignUpAsync(string? email = null)
    {
        var browser = NewBrowser();
        using var response = await SendAsync(browser, "auth/register", new { email = email ?? NewEmail(), password = Password });
        response.EnsureSuccessStatusCode();

        return browser;
    }

    protected static async Task<string> InviteAsync(HttpClient browser)
    {
        using var response = await SendAsync(browser, "household/invite", new { });
        var created = await ReadAsync<InviteRow>(response);

        return created.Invite;
    }

    protected static Task<HttpResponseMessage> SendAsync(HttpClient browser, string path, object body) =>
        browser.PostAsJsonAsync(new Uri($"/api/{path}", UriKind.Relative), body);

    protected static async Task<HttpStatusCode> SendForStatusAsync(HttpClient browser, string path, object body)
    {
        using var response = await SendAsync(browser, path, body);

        return response.StatusCode;
    }

    protected static async Task<Answer> SendForAnswerAsync(HttpClient browser, string path, object body)
    {
        using var response = await SendAsync(browser, path, body);
        var problem = await response.Content.ReadFromJsonAsync<Problem>();

        return new Answer(response.StatusCode, problem?.Detail);
    }

    protected static async Task<Answer> ChangePasswordAsync(HttpClient browser, string current, string replacement)
    {
        using var response = await browser.PutAsJsonAsync(new Uri("/api/auth/password", UriKind.Relative), new { current, @new = replacement });
        var problem = response.IsSuccessStatusCode ? null : await response.Content.ReadFromJsonAsync<Problem>();

        return new Answer(response.StatusCode, problem?.Detail);
    }

    protected static async Task DoAsync(HttpClient browser, string path, object body)
    {
        using var response = await SendAsync(browser, path, body);
        response.EnsureSuccessStatusCode();
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var found = await response.Content.ReadFromJsonAsync<T>();

        return found!;
    }

    protected static async Task RenameAsync(HttpClient browser, string path, string name)
    {
        using var response = await browser.PutAsJsonAsync(new Uri($"/api/{path}/name", UriKind.Relative), new { name });
        response.EnsureSuccessStatusCode();
    }

    protected static async Task SetGoalAsync(HttpClient browser, Guid envelopeId, long cents, string? by = null)
    {
        using var response = await browser.PutAsJsonAsync(new Uri($"/api/envelopes/{envelopeId}/goal", UriKind.Relative), new { goal = cents, by });
        response.EnsureSuccessStatusCode();
    }

    protected static async Task GroupAsync(HttpClient browser, Guid envelopeId, string group)
    {
        using var response = await browser.PutAsJsonAsync(new Uri($"/api/envelopes/{envelopeId}/group", UriKind.Relative), new { name = group });
        response.EnsureSuccessStatusCode();
    }

    protected static async Task MoveShopAsync(HttpClient browser, string shop, string category)
    {
        using var response = await browser.PutAsJsonAsync(new Uri("/api/shops", UriKind.Relative), new { shop, category });
        response.EnsureSuccessStatusCode();
    }

    protected static async Task CorrectBalanceAsync(HttpClient browser, Guid accountId, long cents)
    {
        using var response = await browser.PutAsJsonAsync(new Uri($"/api/accounts/{accountId}/balance", UriKind.Relative), new { balance = cents });
        response.EnsureSuccessStatusCode();
    }

    protected static async Task<Guid> AddAsync(HttpClient browser, string path, object body)
    {
        using var response = await SendAsync(browser, path, body);
        var created = await ReadAsync<CreatedRow>(response);

        return created.Id;
    }

    protected static Task<Guid> OpenAccountAsync(HttpClient browser, string name, long cents) =>
        AddAsync(browser, "accounts", new { name, openingBalance = cents, openedOn = OpeningDay });

    protected static Task<Guid> CreateEnvelopeAsync(HttpClient browser, string name) => AddAsync(browser, "envelopes", new { name });

    protected static async Task<T> GetAsync<T>(HttpClient browser, string path)
    {
        var found = await browser.GetFromJsonAsync<T>(new Uri($"/api/{path}", UriKind.Relative));

        return found!;
    }

    protected static async Task<Download> DownloadAsync(HttpClient browser, string path)
    {
        using var response = await browser.GetAsync(new Uri($"/api/{path}", UriKind.Relative));
        var headers = response.Content.Headers;

        return new Download(headers.ContentType?.MediaType, headers.ContentDisposition?.FileName, Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync()));
    }

    protected static async Task<HttpStatusCode> GetStatusAsync(HttpClient browser, string path)
    {
        using var response = await browser.GetAsync(new Uri($"/api/{path}", UriKind.Relative));

        return response.StatusCode;
    }

    /// <summary>Sends text as it is, also when it isn't what the API expects.</summary>
    /// <param name="browser">Who sends it.</param>
    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The address after /api/.</param>
    /// <param name="type">What the text claims to be, or null to leave that out.</param>
    /// <param name="body">The text.</param>
    protected static async Task<HttpStatusCode> SendTextAsync(HttpClient browser, string method, string path, string? type, string body)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri($"/api/{path}", UriKind.Relative));
        request.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
        request.Content.Headers.TryAddWithoutValidation("Content-Type", type);
        using var response = await browser.SendAsync(request);

        return response.StatusCode;
    }

    protected sealed record Download(string? Type, string? Name, string Text);

    private sealed record InviteRow(string Invite);

    private sealed record CreatedRow(Guid Id);

    private sealed record Problem(string? Detail);
}
