using System.Reflection;
using System.Text;
using BudgetLedger.Application.Addresses;

namespace BudgetLedger.Api.Endpoints;

public static class AppEndpoints
{
    private static readonly MethodInfo WithBody = typeof(AppEndpoints).GetMethod(nameof(HandlerFor), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>Everything about a budget, from the list that the browser version uses too.</summary>
    /// <param name="api">Where the addresses start.</param>
    /// <param name="addresses">The list.</param>
    public static void MapAppEndpoints(this IEndpointRouteBuilder api, AppAddresses addresses)
    {
        foreach (var address in addresses.All)
        {
            var handler = address.Body is null
                ? (HttpContext context, CancellationToken cancellationToken) => AnswerAsync(address, body: null, context, cancellationToken)
                : (Delegate)WithBody.MakeGenericMethod(address.Body).Invoke(obj: null, [address])!;

            api.MapMethods($"/{address.Path}", [address.Method], handler);
        }
    }

    /// <summary>Lets ASP.NET read what was sent, so that it also turns away what can't be read.</summary>
    /// <typeparam name="TBody">What has to be sent.</typeparam>
    /// <param name="address">What is asked for.</param>
    private static Delegate HandlerFor<TBody>(Address address)
        where TBody : notnull =>
        (TBody body, HttpContext context, CancellationToken cancellationToken) => AnswerAsync(address, body, context, cancellationToken);

    private static async Task<IResult> AnswerAsync(Address address, object? body, HttpContext context, CancellationToken cancellationToken)
    {
        var request = context.Request;
        var asked = new Asked(context.User.HouseholdId(), name => (string)request.RouteValues[name]!, name => request.Query[name], cancellationToken);

        try
        {
            return Write(await address.Answer(asked, body));
        }
        catch (FormatException)
        {
            return TypedResults.BadRequest();
        }
    }

    private static IResult Write(Reply reply) => reply switch
    {
        { File: { Name: { } name } file } => Results.File(Encoding.UTF8.GetBytes(file.Text), file.Type, name),
        { File: { } file } => Results.Text(file.Text, file.Type, Encoding.UTF8),
        { Value: { } value } => Results.Json(value),
        _ => Results.Empty,
    };
}
