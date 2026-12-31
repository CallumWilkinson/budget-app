using System.Text.Json;
using System.Text.Json.Serialization;

namespace BudgetLedger.Local;

/// <summary>
/// How a saved event is written.
/// </summary>
/// <param name="SavedAt">When it was saved.</param>
/// <param name="Type">The name of the event's class.</param>
/// <param name="Event">What happened.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record SavedLine(DateTimeOffset SavedAt, string Type, JsonElement Event);
