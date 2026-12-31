using System.Text.Json;
using BudgetLedger.Domain;
using BudgetLedger.Local.Routes;

namespace BudgetLedger.Local;

/// <summary>
/// The whole app without a server, for one budget on one device. It answers the same addresses as the API.
/// It touches no files and no network: whoever uses it gives it the saved events and keeps the new ones.
/// </summary>
public sealed class LocalApp
{
    private readonly LocalLedgerStore _store;
    private readonly Dictionary<string, IRoutes> _routes;

    public LocalApp(TimeProvider clock)
    {
        _store = new LocalLedgerStore(clock);
        var accounts = new AccountRoutes(_store, _store, clock);
        var banks = new BankFileRoutes(_store, _store, clock);
        var budget = new BudgetRoutes(_store, clock);
        var reports = new ReportRoutes(_store, _store, clock);
        _routes = new Dictionary<string, IRoutes>(StringComparer.Ordinal)
        {
            ["accounts"] = accounts,
            ["put-away"] = accounts,
            ["bank-file"] = banks,
            ["shops"] = banks,
            ["bills"] = new BillRoutes(_store, _store, clock),
            ["budget"] = budget,
            ["examples"] = budget,
            ["entries"] = new EntryRoutes(_store, _store, clock),
            ["envelopes"] = new EnvelopeRoutes(_store, clock),
            ["spending"] = reports,
            ["years"] = reports,
            ["history"] = reports,
            ["changes"] = reports,
        };
    }

    /// <summary>
    /// Starts from what was saved before, instead of an empty budget.
    /// </summary>
    /// <param name="saved">The saved events, oldest first, one a line.</param>
    /// <exception cref="RefusedException">The lines are from a newer version, weren't written by this app, or are damaged. Nothing changes.</exception>
    public void Open(IEnumerable<string> saved)
    {
        try
        {
            var history = saved.Select(line => SavedEventJson.Read(line)).ToList();
            Ledger.Replay(history.Select(each => each.Event));
            _store.Replace(history);
        }
        catch (Exception broken) when (broken is JsonException or KeyNotFoundException or ArgumentException)
        {
            throw new RefusedException("This budget has something this version doesn't know. Update Budget Ledger and try again. If that doesn't help, the file may be damaged.");
        }
    }

    /// <summary>
    /// Answers what the app's pages would ask a server.
    /// </summary>
    /// <param name="method">The HTTP method, such as POST.</param>
    /// <param name="address">The address after /api/, such as accounts.</param>
    /// <param name="json">What was sent, or nothing.</param>
    public async Task<LocalAnswer> AnswerAsync(string method, string address, string json)
    {
        var before = _store.Count;

        try
        {
            var request = LocalRequest.Read(method, address, json);

            var routes = _routes.GetValueOrDefault(request.Path.FirstOrDefault("")) ?? throw new UnknownAddressException();
            var answer = await routes.Answer(request);

            return new LocalAnswer(200, answer.Type, answer.Body, [.. _store.After(before).Select(SavedEventJson.Write)]);
        }
        catch (UnknownAddressException unknown)
        {
            return Refuse(404, unknown.Message);
        }
        catch (RefusedException refused)
        {
            return Refuse(422, refused.Message);
        }
        catch (Exception wrong) when (wrong is JsonException or FormatException)
        {
            return Refuse(400, "That can't be read.");
        }
    }

    private static LocalAnswer Refuse(int status, string reason) => new(status, Reply.Json, LocalJson.Write(new Refusal(reason)), []);
}
