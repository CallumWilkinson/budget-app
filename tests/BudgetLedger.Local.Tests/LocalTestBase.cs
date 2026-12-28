using System.Text.Json;
using System.Text.Json.Nodes;

namespace BudgetLedger.Local.Tests;

/// <summary>
/// Runs the app without a server, with the clock stopped at noon on 10 March 2026 in Melbourne.
/// </summary>
public abstract class LocalTestBase
{
    private static readonly DateTimeOffset Noon = new(2026, 3, 10, 1, 0, 0, TimeSpan.Zero);

    /// <summary>Starts the app with an empty budget.</summary>
    /// <param name="daysLater">How many days after 10 March 2026 it is.</param>
    protected static LocalApp StartApp(int daysLater = 0) => new(new FixedClock(Noon.AddTicks(daysLater * TimeSpan.TicksPerDay)));

    protected static Task<LocalAnswer> GetAsync(LocalApp app, string address) => app.AnswerAsync("GET", address, "");

    protected static Task<LocalAnswer> PostAsync(LocalApp app, string address, object body) =>
        app.AnswerAsync("POST", address, JsonSerializer.Serialize(body));

    /// <summary>Adds something, and returns its ID.</summary>
    /// <param name="app">The app.</param>
    /// <param name="address">Where to send it.</param>
    /// <param name="body">What to add.</param>
    protected static async Task<Guid> AddAsync(LocalApp app, string address, object body)
    {
        var answer = await PostAsync(app, address, body);

        return JsonDocument.Parse(answer.Body).RootElement.GetProperty("id").GetGuid();
    }

    protected static Task<Guid> OpenAccountAsync(LocalApp app, long cents) =>
        AddAsync(app, "accounts", new { name = "Everyday", openingBalance = cents, openedOn = "2026-01-01" });

    protected static Task<Guid> RecordPayAsync(LocalApp app, Guid accountId, string date, string description) =>
        AddAsync(app, "entries/income", new { accountId, amount = 50_00, date, description });

    protected static async Task<IReadOnlyList<long>> ListBalancesAsync(LocalApp app)
    {
        var answer = await GetAsync(app, "accounts");

        return [.. JsonDocument.Parse(answer.Body).RootElement.EnumerateArray().Select(account => account.GetProperty("balance").GetInt64())];
    }

    protected static async Task<IReadOnlyList<string?>> ListDescriptionsAsync(LocalApp app, string month)
    {
        var answer = await GetAsync(app, $"entries/{month}");

        return [.. JsonDocument.Parse(answer.Body).RootElement.EnumerateArray().Select(entry => entry.GetProperty("description").GetString())];
    }

    /// <summary>Tries to open saved lines, and says why it was refused, or null when it wasn't.</summary>
    /// <param name="app">The app.</param>
    /// <param name="saved">The lines.</param>
    protected static string? TryToOpen(LocalApp app, params string[] saved)
    {
        try
        {
            app.Open(saved);

            return null;
        }
        catch (Domain.RefusedException refused)
        {
            return refused.Message;
        }
    }

    /// <summary>Which kind of event a saved line holds.</summary>
    /// <param name="line">The line.</param>
    protected static string KindOf(string line) => JsonNode.Parse(line)!["type"]!.GetValue<string>();

    /// <summary>The fields of a saved line that are gone or different after the app has read it.</summary>
    /// <param name="line">The line.</param>
    protected static IEnumerable<string> ListWhatIsLost(string line)
    {
        var kept = JsonNode.Parse(SavedEventJson.Write(SavedEventJson.Read(line)))!["event"]!.AsObject();

        return JsonNode.Parse(line)!["event"]!.AsObject()
            .Where(field => !kept.TryGetPropertyValue(field.Key, out var value) || !JsonNode.DeepEquals(field.Value, value))
            .Select(field => field.Key);
    }
}
