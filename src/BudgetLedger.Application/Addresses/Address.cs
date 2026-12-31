namespace BudgetLedger.Application.Addresses;

/// <summary>
/// One thing that the web app can ask for. The server and the browser version both answer these.
/// </summary>
/// <param name="Method">The HTTP method, such as POST.</param>
/// <param name="Path">What comes after /api/, with a name in place of what differs, such as "accounts/{id:guid}/close".</param>
/// <param name="Body">What has to be sent along, or null for nothing.</param>
/// <param name="Answer">Does what was asked, given what was sent along.</param>
public sealed record Address(string Method, string Path, Type? Body, Func<Asked, object?, Task<Reply>> Answer)
{
    internal static Address Get(string path, Func<Asked, Task<Reply>> answer) => new("GET", path, null, (asked, _) => answer(asked));

    internal static Address Post(string path, Func<Asked, Task<Reply>> answer) => new("POST", path, null, (asked, _) => answer(asked));

    internal static Address Post<TBody>(string path, Func<Asked, TBody, Task<Reply>> answer) => With("POST", path, answer);

    internal static Address Put<TBody>(string path, Func<Asked, TBody, Task<Reply>> answer) => With("PUT", path, answer);

    private static Address With<TBody>(string method, string path, Func<Asked, TBody, Task<Reply>> answer) =>
        new(method, path, typeof(TBody), (asked, body) => answer(asked, (TBody)body!));
}
