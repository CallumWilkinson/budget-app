using System.Text.Json;
using BudgetLedger.Application.Addresses;
using BudgetLedger.Domain;

namespace BudgetLedger.Local;

/// <summary>
/// The whole app without a server, for one budget on one device. It answers the same addresses as the API.
/// It touches no files and no network: whoever uses it gives it the saved events and keeps the new ones.
/// </summary>
public sealed class LocalApp
{
    private const string _json = "application/json";

    private readonly LocalLedgerStore _store;
    private readonly IReadOnlyList<Address> _addresses;

    public LocalApp(TimeProvider clock)
    {
        _store = new LocalLedgerStore(clock);
        _addresses = new AppAddresses(_store, _store, clock).All;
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
            var request = LocalRequest.Read(method, address);
            var found = request.FindIn(_addresses);
            var body = found.Body is null ? null : LocalJson.Read(json, found.Body);
            var (type, text) = Write(await found.Answer(request.AskedOf(found), body));

            return new LocalAnswer(200, type, text, [.. _store.After(before).Select(SavedEventJson.Write)]);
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

    private static (string Type, string Text) Write(Reply reply) => reply switch
    {
        { File: { } file } => (file.Type, file.Text),
        { Value: { } value } => (_json, LocalJson.Write(value, reply.ValueType)),
        _ => (_json, ""),
    };

    private static LocalAnswer Refuse(int status, string reason) => new(status, _json, LocalJson.Write(new Refusal(reason), typeof(Refusal)), []);
}
