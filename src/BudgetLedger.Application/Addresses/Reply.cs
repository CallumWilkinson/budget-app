namespace BudgetLedger.Application.Addresses;

/// <summary>
/// The answer to one request, made from what a command or query returns.
/// </summary>
/// <param name="Value">What to write as JSON, or null when there is nothing to say or a file to send.</param>
/// <param name="ValueType">What the value was declared as, because the browser version only knows how to write those.</param>
/// <param name="File">A file to send instead.</param>
public sealed record Reply(object? Value, Type ValueType, TextFile? File = null)
{
    internal static async Task<Reply> With<T>(Task<T> answer) => new(await answer, typeof(T));

    internal static async Task<Reply> WithId(Task<Guid> id) => new(new Created(await id), typeof(Created));

    internal static async Task<Reply> WithNothing(Task change)
    {
        await change;

        return new Reply(null, typeof(object));
    }

    internal static async Task<Reply> WithFile(string type, string? name, Task<string> text) => new(null, typeof(object), new TextFile(type, name, await text));
}
