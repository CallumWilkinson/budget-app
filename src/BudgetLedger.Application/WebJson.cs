using System.Text.Json;
using System.Text.Json.Serialization;
using BudgetLedger.Application.Ledgers;

namespace BudgetLedger.Application;

/// <summary>
/// How requests and answers are written, the same with a server or without.
/// </summary>
public static class WebJson
{
    public static void Configure(JsonSerializerOptions options)
    {
        options.Converters.Add(new MoneyJsonConverter());
        options.Converters.Add(new JsonStringEnumConverter());
        // A missing or null field is a bad request, not a null that fails later.
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
    }
}
