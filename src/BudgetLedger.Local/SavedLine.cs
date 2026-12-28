using System.Text.Json;

namespace BudgetLedger.Local;

/// <summary>
/// How a saved event is written.
/// </summary>
/// <param name="SavedAt">When it was saved.</param>
/// <param name="Type">The name of the event's class.</param>
/// <param name="Event">What happened.</param>
internal sealed record SavedLine(DateTimeOffset SavedAt, string Type, JsonElement Event);
