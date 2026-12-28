using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using BudgetLedger.Domain;
using BudgetLedger.Local;

namespace BudgetLedger.Browser;

/// <summary>
/// What the web pages call when there is no server: the whole app, running inside the browser.
/// </summary>
[SupportedOSPlatform("browser")]
internal static partial class Engine
{
    private static readonly LocalApp App = new(TimeProvider.System);

    private static void Main()
    {
        // The pages call the methods below, so there is nothing to do when the program starts.
    }

    /// <summary>Starts from what was saved before. Returns why it can't, or null when it did.</summary>
    /// <param name="saved">The saved events, oldest first.</param>
    [JSExport]
    private static string? Open(string[] saved)
    {
        try
        {
            App.Open(saved);

            return null;
        }
        catch (RefusedException refused)
        {
            return refused.Message;
        }
    }

    [JSExport]
    private static async Task<string> Answer(string method, string address, string json) =>
        JsonSerializer.Serialize(await App.AnswerAsync(method, address, json), AnswerJson.Default.LocalAnswer);
}
