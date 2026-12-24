using BudgetLedger.Application;

namespace BudgetLedger.Local;

/// <summary>
/// The answer to one request, made from what a command or query returns.
/// </summary>
/// <param name="Type">What the body is, such as application/json.</param>
/// <param name="Body">The answer, or nothing.</param>
internal sealed record Reply(string Type, string Body)
{
    public const string Json = "application/json";

    public static async Task<Reply> With<T>(Task<T> answer) => new(Json, LocalJson.Write(await answer));

    public static async Task<Reply> WithId(Task<Guid> id) => new(Json, LocalJson.Write(new Created(await id)));

    public static async Task<Reply> WithFile(string type, Task<string> text) => new(type, await text);

    public static async Task<Reply> WithNothing(Task change)
    {
        await change;

        return new Reply(Json, "");
    }
}
