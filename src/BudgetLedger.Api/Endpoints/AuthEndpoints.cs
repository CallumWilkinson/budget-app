using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading.RateLimiting;
using BudgetLedger.Infrastructure.Users;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace BudgetLedger.Api.Endpoints;

public static class AuthEndpoints
{
    private const int _longestEmail = 254;

    /// <summary>
    /// Lets one password per email be checked or changed at a time. Otherwise many guesses sent at once would all be
    /// checked before any of them counted towards locking the account.
    /// shortcut: works for one server; move the count into the database if the app ever runs on several.
    /// </summary>
    private static readonly PartitionedRateLimiter<string> SignInTurns = PartitionedRateLimiter.Create<string, string>(email =>
        RateLimitPartition.GetConcurrencyLimiter(email, _ => new ConcurrencyLimiterOptions { PermitLimit = 1, QueueLimit = 10 }), StringComparer.Ordinal);

    public static void MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");
        auth.MapPost("/register", RegisterAsync).AllowAnonymous().RequireRateLimiting(SignInLimit.Name);
        auth.MapPost("/login", LogInAsync).AllowAnonymous().RequireRateLimiting(SignInLimit.Name);
        auth.MapPut("/password", ChangePasswordAsync).RequireRateLimiting(SignInLimit.Name);
        auth.MapPost("/logout", (SignInManager<User> signIn) => signIn.SignOutAsync());
        auth.MapGet("/me", (ClaimsPrincipal user) => new SignedInUser(user.Identity!.Name!));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> RegisterAsync(NewUser newUser, UserManager<User> users, SignInManager<User> signIn, Invites invites, CancellationToken cancellationToken)
    {
        if (!IsEmail(newUser.Email))
        {
            return Refuse("Enter a valid email address.");
        }

        var household = newUser.Invite is { } invite ? await invites.HouseholdForAsync(invite, cancellationToken) : Guid.CreateVersion7();

        if (household is not { } householdId)
        {
            return Refuse("That invite doesn't work any more. Links last a week, and stop when somebody joins. Ask for a new one.");
        }

        var user = new User { UserName = newUser.Email, HouseholdId = householdId };
        var result = await users.CreateAsync(user, newUser.Password);

        if (!result.Succeeded)
        {
            return Refuse(result);
        }

        await signIn.SignInAsync(user, isPersistent: true);

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> LogInAsync(Credentials credentials, SignInManager<User> signIn, CancellationToken cancellationToken)
    {
        // One answer for every failure, so that nobody can find out which emails have an account.
        return IsEmail(credentials.Email) && await IsRightPasswordAsync(credentials, signIn, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.Problem("That email and password don't match, or there were too many tries. Wait 5 minutes and try again.", statusCode: StatusCodes.Status401Unauthorized);
    }

    private static async Task<bool> IsRightPasswordAsync(Credentials credentials, SignInManager<User> signIn, CancellationToken cancellationToken)
    {
        using var turn = await SignInTurns.AcquireAsync(credentials.Email.ToUpperInvariant(), cancellationToken: cancellationToken);

        return turn.IsAcquired
            && (await signIn.PasswordSignInAsync(credentials.Email, credentials.Password, isPersistent: true, lockoutOnFailure: true)).Succeeded;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ChangePasswordAsync(NewPassword passwords, ClaimsPrincipal person, UserManager<User> users, SignInManager<User> signIn, CancellationToken cancellationToken)
    {
        // A wrong sign-in saves the user to count it. At the same moment as this, it would put the old password back.
        using var turn = await SignInTurns.AcquireAsync(person.Identity!.Name!.ToUpperInvariant(), cancellationToken: cancellationToken);

        if (!turn.IsAcquired)
        {
            return Refuse("Too many tries. Wait a minute and try again.");
        }

        var user = (await users.GetUserAsync(person))!;
        var result = await users.ChangePasswordAsync(user, passwords.Current, passwords.New);

        if (!result.Succeeded)
        {
            return Refuse(result);
        }

        // Every other device is signed out, but not this one.
        await signIn.RefreshSignInAsync(user);

        return TypedResults.NoContent();
    }

    private static ProblemHttpResult Refuse(IdentityResult result) => Refuse(string.Join(' ', result.Errors.Select(error => error.Description)));

    private static ProblemHttpResult Refuse(string reason) => TypedResults.Problem(reason, statusCode: StatusCodes.Status422UnprocessableEntity);

    private static bool IsEmail(string text) =>
        // Plain ASCII only: Identity treats some look-alike letters as the same email, which would give one email several turns.
        text.Length <= _longestEmail && text.All(letter => letter is > ' ' and <= '~') && new EmailAddressAttribute().IsValid(text);

    internal sealed record Credentials(string Email, string Password);

    internal sealed record NewUser(string Email, string Password, string? Invite = null);

    internal sealed record NewPassword(string Current, string New);

    internal sealed record SignedInUser(string Email);
}
