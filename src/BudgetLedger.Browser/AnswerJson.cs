using System.Text.Json.Serialization;
using BudgetLedger.Local;

namespace BudgetLedger.Browser;

/// <summary>
/// Writes answers for JavaScript to read.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(LocalAnswer))]
internal sealed partial class AnswerJson : JsonSerializerContext;
