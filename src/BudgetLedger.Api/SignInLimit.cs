using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;

namespace BudgetLedger.Api;

/// <summary>
/// Limits how often one internet address can sign in or sign up, because checking a password is slow on purpose
/// and a flood of them would stop the app for everyone.
/// </summary>
public static class SignInLimit
{
    public const string Name = "sign-in";

    private const int _defaultPerMinute = 30;

    private const int _homeBytes = 8;

    public static void AddSignInLimit(this IServiceCollection services, IConfiguration configuration)
    {
        var perMinute = configuration.GetValue("SignInsPerMinute", _defaultPerMinute);

        services.AddRateLimiter(options =>
        {
            options.AddPolicy(Name, context => RateLimitPartition.GetFixedWindowLimiter(
                HomeOf(context.Connection.RemoteIpAddress),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) }));
            options.OnRejected = async (context, _) => await TypedResults
                .Problem("Too many tries. Wait a minute and try again.", statusCode: StatusCodes.Status429TooManyRequests)
                .ExecuteAsync(context.HttpContext);
        });
    }

    /// <summary>
    /// An internet provider gives one home a whole range of IPv6 addresses, which all start with the same 8 bytes.
    /// </summary>
    /// <param name="address">The visitor's address.</param>
    /// <returns>The same text for every address of one home.</returns>
    private static string HomeOf(IPAddress? address) => address switch
    {
        null => "",
        { IsIPv4MappedToIPv6: true } => address.MapToIPv4().ToString(),
        { AddressFamily: AddressFamily.InterNetworkV6 } => Convert.ToHexString(address.GetAddressBytes(), 0, _homeBytes),
        _ => address.ToString(),
    };
}
