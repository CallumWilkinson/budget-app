using System.Text.Json;
using System.Text.Json.Serialization;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Ledgers;

/// <summary>
/// Writes money as a whole number of cents, both in saved events and to the web app.
/// </summary>
public sealed class MoneyJsonConverter : JsonConverter<Money>
{
    public override Money Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(reader.GetInt64());

    public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options) => writer.WriteNumberValue(value.Cents);
}
