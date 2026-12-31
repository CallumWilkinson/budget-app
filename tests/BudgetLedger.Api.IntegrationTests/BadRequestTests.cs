using System.Net;
using System.Text;
using BudgetLedger.Api.IntegrationTests.Infrastructure;

namespace BudgetLedger.Api.IntegrationTests;

/// <summary>
/// The web app never sends these, but a stranger can. None of them may look like a mistake in the server.
/// </summary>
/// <param name="factory">The API under test.</param>
public sealed class BadRequestTests(PostgresApiFactory factory) : HouseholdTestBase(factory)
{
    private const string _json = "application/json";
    private const string _groceries = "b0d9e700-0000-7000-8000-000000000002";

    [Theory]
    [InlineData("POST", "envelopes", _json, """{"name":""", HttpStatusCode.BadRequest)]
    [InlineData("POST", "envelopes", _json, "{}", HttpStatusCode.BadRequest)]
    [InlineData("POST", "envelopes", _json, """{"name":null}""", HttpStatusCode.BadRequest)]
    [InlineData("POST", "envelopes", _json, "null", HttpStatusCode.BadRequest)]
    [InlineData("POST", "envelopes", _json, "", HttpStatusCode.BadRequest)]
    [InlineData("POST", "envelopes", "text/plain", """{"name":"Groceries"}""", HttpStatusCode.NotFound)]
    [InlineData("POST", "envelopes", null, """{"name":"Groceries"}""", HttpStatusCode.NotFound)]
    [InlineData("POST", "budget/2026-13/assign", _json, $$"""{"envelopeId":"{{_groceries}}","amount":500}""", HttpStatusCode.BadRequest)]
    [InlineData("POST", "budget/2026-01/assign", _json, $$"""{"envelopeId":"{{_groceries}}","amount":5.5}""", HttpStatusCode.BadRequest)]
    [InlineData("POST", "budget/2026-01/assign", _json, """{"envelopeId":"groceries","amount":500}""", HttpStatusCode.BadRequest)]
    [InlineData("POST", "budget/2026-01/goals", _json, """{"name":""", HttpStatusCode.UnprocessableEntity)]
    [InlineData("POST", "budget/2026-01/goals", null, "", HttpStatusCode.UnprocessableEntity)]
    [InlineData("PUT", "envelopes/groceries/name", _json, """{"name":"Food"}""", HttpStatusCode.NotFound)]
    [InlineData("DELETE", $"envelopes/{_groceries}/name", _json, """{"name":"Food"}""", HttpStatusCode.NotFound)]
    [InlineData("POST", "envelopes/", _json, """{"name":"Groceries"}""", HttpStatusCode.OK)]
    [InlineData("POST", "Envelopes", _json, """{"name":"Groceries","colour":"green"}""", HttpStatusCode.OK)]
    public async Task Given_AnUnusualRequest_When_ItIsSent_Then_TheStatusSaysWhatIsWrong(string method, string path, string? type, string body, HttpStatusCode expected)
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var status = await SendTextAsync(browser, method, path, type, body);

        // Then
        status.Should().Be(expected);
    }

    [Theory]
    [InlineData("entries/find", HttpStatusCode.BadRequest)]
    [InlineData("entries/find?word=cafe", HttpStatusCode.BadRequest)]
    [InlineData("entries/find?text=", HttpStatusCode.OK)]
    [InlineData("spending/2026-01/groceries", HttpStatusCode.NotFound)]
    [InlineData("history/2026-1-1", HttpStatusCode.OK)]
    [InlineData("nowhere", HttpStatusCode.NotFound)]
    public async Task Given_AnUnusualAddress_When_ItIsAsked_Then_TheStatusSaysWhatIsWrong(string path, HttpStatusCode expected)
    {
        // Given
        using var browser = await SignUpAsync();

        // When
        var status = await GetStatusAsync(browser, path);

        // Then
        status.Should().Be(expected);
    }

    private static async Task<HttpStatusCode> SendTextAsync(HttpClient browser, string method, string path, string? type, string body)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri($"/api/{path}", UriKind.Relative));
        request.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
        request.Content.Headers.TryAddWithoutValidation("Content-Type", type);
        using var response = await browser.SendAsync(request);

        return response.StatusCode;
    }
}
