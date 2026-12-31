using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using BudgetLedger.Local;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Asks the API and the app without a server for the same things, in the same order.
/// </summary>
/// <param name="factory">The API under test.</param>
public abstract partial class SameAnswersTestBase(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    private readonly PostgresApiFactory _factory = factory;

    /// <summary>Asks for one thing. Returns the status and the answer.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="address">The address after /api/.</param>
    /// <param name="body">What to send, or null for nothing.</param>
    protected delegate Task<(int Status, string Body)> Ask(string method, string address, object? body);

    protected async Task<IReadOnlyList<Exchange>> UseTheApiAsync()
    {
        using var browser = await SignUpAsync();

        return await UseEveryAddressAsync(async (method, address, body) =>
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), new Uri($"/api/{address}", UriKind.Relative)) { Content = body is null ? null : JsonContent.Create(body) };
            using var response = await browser.SendAsync(request);

            return ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        });
    }

    protected static Task<IReadOnlyList<Exchange>> UseTheLocalAppAsync()
    {
        var app = new LocalApp(TimeProvider.System);

        return UseEveryAddressAsync(async (method, address, body) =>
        {
            var answer = await app.AnswerAsync(method, address, body is null ? "" : JsonSerializer.Serialize(body));

            // Reading text over HTTP drops the invisible mark that tells Excel how the file is written.
            return (answer.Status, answer.Body.TrimStart('\uFEFF'));
        });
    }

    /// <summary>One line for each exchange, so that a failure shows the first answer that differs.</summary>
    /// <param name="exchanges">What was asked and answered.</param>
    protected static string WriteDown(IReadOnlyList<Exchange> exchanges) =>
        string.Join('\n', exchanges.Select(exchange => $"{exchange.Address} {exchange.Status} {exchange.Body}"));

    /// <summary>Every address of the API, except those that are about the server and who uses it, such as "POST accounts/{id:guid}/close".</summary>
    protected IReadOnlyList<string> ListAddresses() =>
        [.. ListEveryAddress().Where(address => !address.Contains(" auth/", StringComparison.Ordinal) && !address.Contains(" household/", StringComparison.Ordinal) && !address.Equals("GET info", StringComparison.Ordinal))];

    private IReadOnlyList<string> ListEveryAddress() =>
        [.. _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            // An address without a method only says that nothing is there.
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal) && endpoint.Metadata.GetMetadata<HttpMethodMetadata>() is not null)
            .Select(endpoint => $"{endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0]} {endpoint.RoutePattern.RawText!["/api/".Length..].TrimEnd('/')}")];

    /// <summary>Asks for every address once, with something in each gap. Returns the statuses.</summary>
    /// <param name="browser">Who asks.</param>
    /// <param name="except">The addresses to leave out.</param>
    protected Task<HttpStatusCode[]> AskEveryAddressAsync(HttpClient browser, IReadOnlyList<string> except) =>
        Task.WhenAll(ListEveryAddress().Except(except, StringComparer.Ordinal).Select(async address =>
        {
            var parts = address.Split(' ');
            using var request = new HttpRequestMessage(new HttpMethod(parts[0]), new Uri($"/api/{Gap().Replace(parts[1], Guid.Empty.ToString())}", UriKind.Relative));
            request.Content = JsonContent.Create(new { });
            using var response = await browser.SendAsync(request);

            return response.StatusCode;
        }));

    /// <summary>A few months of a household's life that uses every address at least once.</summary>
    /// <param name="ask">Who answers.</param>
    private static async Task<IReadOnlyList<Exchange>> UseEveryAddressAsync(Ask ask)
    {
        var talk = new Conversation(ask);
        var home = await SetUpAsync(talk);
        await MoveMoneyAsync(talk, home);
        await PayBillsAsync(talk, home);
        await ImportAndTidyUpAsync(talk, home);
        await LookAtEverythingAsync(talk, home);

        return talk.Exchanges;
    }

    private static async Task<Home> SetUpAsync(Conversation talk)
    {
        var everyday = await talk.AddAsync("accounts", new { name = "Everyday", openingBalance = 5000_00, openedOn = "2026-01-01" });
        var savings = await talk.AddAsync("accounts", new { name = "Savings", openingBalance = 100_00, openedOn = "2026-01-01" });
        var groceries = await talk.AddAsync("envelopes", new { name = "Groceries" });
        var rent = await talk.AddAsync("envelopes", new { name = "Rent" });
        await talk.DoAsync("POST", "envelopes/many", "", new { envelopes = new[] { new { name = "Fun", group = "Extras" } } });
        await talk.DoAsync("PUT", "accounts/{id:guid}/name", $"accounts/{savings}/name", new { name = "Rainy day" });
        await talk.DoAsync("PUT", "accounts/{id:guid}/balance", $"accounts/{savings}/balance", new { balance = 150_00 });
        await talk.DoAsync("PUT", "envelopes/{id:guid}/name", $"envelopes/{groceries}/name", new { name = "Food" });
        await talk.DoAsync("PUT", "envelopes/{id:guid}/goal", $"envelopes/{groceries}/goal", new { goal = 300_00, by = (string?)null });
        await talk.DoAsync("PUT", "envelopes/{id:guid}/group", $"envelopes/{groceries}/group", new { name = "Needs" });

        return new Home(everyday, savings, groceries, rent);
    }

    private static async Task MoveMoneyAsync(Conversation talk, Home home)
    {
        var (everyday, savings, groceries, rent) = home;
        var month = $"{TodayInMelbourne():yyyy-MM}";

        await talk.DoAsync("POST", "budget/{month}/assign", "budget/2026-01/assign", new { envelopeId = rent, amount = 900_00 });
        await talk.DoAsync("POST", "budget/{month}/same-as-last-month", "budget/2026-02/same-as-last-month", new { });
        await talk.DoAsync("POST", "budget/{month}/assign-many", $"budget/{month}/assign-many", new { envelopes = new[] { new { envelopeId = rent, amount = 50_00 } } });
        await talk.DoAsync("POST", "budget/{month}/goals", $"budget/{month}/goals", new { });
        await talk.DoAsync("POST", "budget/{month}/take-back", $"budget/{month}/take-back", new { envelopeId = rent, amount = 10_00 });
        await talk.DoAsync("POST", "budget/{month}/move", $"budget/{month}/move", new { fromEnvelopeId = rent, toEnvelopeId = groceries, amount = 5_00 });

        await talk.AddAsync("entries/income", new { accountId = everyday, amount = 2000_00, date = "2026-01-15", description = "Pay" });
        var spending = await talk.AddAsync("entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 700_00, date = "2026-01-16", description = "Café" });
        await talk.AddAsync("entries/spending", new { accountId = everyday, envelopeId = groceries, amount = 650_00, date = "2026-01-17", description = "Café", replaces = spending });
        // Both parts are the same, because the order of two entries saved at the same moment is up to chance.
        await talk.DoAsync("POST", "entries/split", "", new { accountId = everyday, date = "2026-01-18", description = "Big shop", parts = new[] { new { envelopeId = groceries, amount = 10_00 }, new { envelopeId = groceries, amount = 10_00 } } });
        await talk.AddAsync("entries/refund", new { accountId = everyday, envelopeId = groceries, amount = 5_00, date = "2026-01-19", description = "Returned" });
        var transfer = await talk.AddAsync("entries/transfer", new { fromAccountId = everyday, toAccountId = savings, amount = 25_00, date = "2026-01-20", description = "Save" });
        await talk.DoAsync("POST", "entries/{id:guid}/undo", $"entries/{transfer}/undo", new { });
        await talk.DoAsync("POST", "budget/{month}/cover-overspending", $"budget/{month}/cover-overspending", new { });
    }

    private static async Task PayBillsAsync(Conversation talk, Home home)
    {
        var today = TodayInMelbourne();
        var bill = await talk.AddAsync("bills", new { name = "Rent", accountId = home.Everyday, envelopeId = home.Rent, amount = 400_00, firstDue = today, every = "Monthly", toAccountId = (Guid?)null });
        await talk.DoAsync("PUT", "bills/{id:guid}", $"bills/{bill}", new { due = today, name = "Rent", accountId = home.Everyday, envelopeId = home.Rent, amount = 410_00, firstDue = today, every = "Weekly", toAccountId = (Guid?)null });
        await talk.DoAsync("POST", "bills/{id:guid}/pay", $"bills/{bill}/pay", new { due = today, amount = 410_00, paidOn = today });
        await talk.DoAsync("POST", "bills/{id:guid}/skip", $"bills/{bill}/skip", new { due = today.AddDays(7) });
        var stopped = await talk.AddAsync("bills", new { name = "Gym", accountId = home.Everyday, envelopeId = home.Rent, amount = 20_00, firstDue = today, every = "Fortnightly", toAccountId = (Guid?)null });
        await talk.DoAsync("POST", "bills/{id:guid}/stop", $"bills/{stopped}/stop", new { });
    }

    private static async Task ImportAndTidyUpAsync(Conversation talk, Home home)
    {
        var preview = await talk.DoAsync("POST", "accounts/{accountId:guid}/import/preview", $"accounts/{home.Everyday}/import/preview", new { csv = "Date,Description,Amount\n21/01/2026,Cafe,-4.50\n15/01/2026,Pay,2000.00" });
        var line = JsonDocument.Parse(preview).RootElement[0].GetProperty("id").GetGuid();
        await talk.DoAsync("POST", "accounts/{accountId:guid}/import", $"accounts/{home.Everyday}/import", new { rows = new[] { new { id = line, date = "2026-01-21", amount = -4_50, description = "Cafe", envelopeId = home.Groceries } } });

        await talk.DoAsync("POST", "bank-file", "bank-file", new { csv = "05/02/2026,-12.00,ALDI 45\n06/02/2026,-7.00,ZYXW 12", accountId = home.Everyday });
        await talk.LookAsync("shops");

        // Opened on the day that a bank file opens an account, so the budget asks for its balance.
        var card = await talk.AddAsync("accounts", new { name = "Card", openingBalance = 0, openedOn = "2000-01-01" });
        await talk.DoAsync("POST", "bank-file", "bank-file", new { csv = "07/02/2026,-30.00,ALDI 45", accountId = card });
        await talk.LookAsync("budget/{month}", "budget/2026-02");
        await talk.DoAsync("POST", "accounts/{id:guid}/start", $"accounts/{card}/start", new { balance = -45_00, lastDay = "2026-02-07" });
        await talk.DoAsync("PUT", "shops", "shops", new { shop = "ZYXW", category = "Pets" });

        // Only an empty envelope or account can be put away.
        var unused = await talk.AddAsync("envelopes", new { name = "Unused" });
        var empty = await talk.AddAsync("accounts", new { name = "Old bank", openingBalance = 0, openedOn = "2026-01-01" });
        await talk.DoAsync("POST", "envelopes/{id:guid}/archive", $"envelopes/{unused}/archive", new { });
        await talk.DoAsync("POST", "accounts/{id:guid}/close", $"accounts/{empty}/close", new { });
        await talk.LookAsync("put-away");
        await talk.DoAsync("POST", "envelopes/{id:guid}/restore", $"envelopes/{unused}/restore", new { });
        await talk.DoAsync("POST", "accounts/{id:guid}/reopen", $"accounts/{empty}/reopen", new { });
    }

    private static async Task LookAtEverythingAsync(Conversation talk, Home home)
    {
        var today = TodayInMelbourne();
        await talk.LookAsync("accounts");
        await talk.LookAsync("bills");
        await talk.LookAsync("bills/ahead");
        await talk.LookAsync("bills/regular");
        await talk.LookAsync("bills/calendar.ics");
        await talk.LookAsync("budget/{month}", "budget/2026-01");
        await talk.LookAsync("budget/{month}", $"budget/{today:yyyy-MM}");
        await talk.LookAsync("entries/{month}", "entries/2026-01");
        await talk.LookAsync("entries/find", "entries/find?text=caf%C3%A9");
        await talk.LookAsync("entries/export");
        await talk.LookAsync("spending/{month}", "spending/2026-01");
        await talk.LookAsync("spending/{month}/{envelopeId:guid}", $"spending/2026-01/{home.Groceries}");
        await talk.LookAsync("years/{lastMonth}", "years/2026-06");
        await talk.LookAsync("history/{day}", $"history/{today:yyyy-MM-dd}");
        await talk.LookAsync("changes");

        // Examples need an empty budget, so both refuse; clearing refuses too, because this isn't example money.
        await talk.DoAsync("POST", "examples", "", new { });
        await talk.DoAsync("POST", "examples/clear", "", new { });
    }

    [GeneratedRegex("{[^}]+}", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Gap();

    private sealed record Home(Guid Everyday, Guid Savings, Guid Groceries, Guid Rent);

    /// <summary>
    /// Something that was asked, and what came back.
    /// </summary>
    /// <param name="Address">The API's address for it, such as "GET accounts".</param>
    /// <param name="Status">The HTTP status code.</param>
    /// <param name="Body">The answer, with every random ID and time replaced.</param>
    protected sealed record Exchange(string Address, int Status, string Body);

    private sealed partial class Conversation(Ask ask)
    {
        private readonly List<Exchange> _exchanges = [];
        private readonly List<string> _ids = [];

        public IReadOnlyList<Exchange> Exchanges => _exchanges;

        public Task<string> LookAsync(string route, string address = "") => DoAsync("GET", route, address, body: null);

        public async Task<Guid> AddAsync(string route, object body) =>
            JsonDocument.Parse(await DoAsync("POST", route, route, body)).RootElement.GetProperty("id").GetGuid();

        public async Task<string> DoAsync(string method, string route, string address, object? body)
        {
            var (status, answer) = await ask(method, address.Length == 0 ? route : address, body);
            _exchanges.Add(new Exchange($"{method} {route}", status, status == 200 ? WithoutChance(answer) : ReasonIn(answer)));

            return answer;
        }

        private static string ReasonIn(string problem) => JsonDocument.Parse(problem).RootElement.GetProperty("detail").GetString()!;

        /// <summary>Two runs never make the same IDs or save at the same time, and only the API knows who somebody is.</summary>
        /// <param name="answer">What came back.</param>
        private string WithoutChance(string answer) =>
            Time().Replace(Person().Replace(Id().Replace(answer, found => NumberOf(found.Value)), "\"by\":null"), "time");

        private string NumberOf(string id)
        {
            if (!_ids.Contains(id, StringComparer.Ordinal))
            {
                _ids.Add(id);
            }

            return $"id{_ids.IndexOf(id)}";
        }

        [GeneratedRegex("[0-9a-f]{8}-?([0-9a-f]{4}-?){3}[0-9a-f]{12}", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
        private static partial Regex Id();

        [GeneratedRegex("\"by\":\"[^\"]*\"", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
        private static partial Regex Person();

        [GeneratedRegex(@"\d{4}-\d\d-\d\dT[^""]+|\d{8}T\d{6}Z", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
        private static partial Regex Time();
    }
}
