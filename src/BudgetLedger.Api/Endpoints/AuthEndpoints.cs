using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BudgetLedger.Infrastructure.Users;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace BudgetLedger.Api.Endpoints;

public static class AuthEndpoints
{
    private const int _longestEmail = 254;

    public static void MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");
        auth.MapPost("/register", RegisterAsync).AllowAnonymous();
        auth.MapPost("/login", LogInAsync).AllowAnonymous();
        auth.MapPost("/logout", (SignInManager<User> signIn) => signIn.SignOutAsync());
        auth.MapGet("/me", (ClaimsPrincipal user) => new SignedInUser(user.Identity!.Name!));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> RegisterAsync(Credentials credentials, UserManager<User> users, SignInManager<User> signIn)
    {
        if (credentials.Email.Length > _longestEmail || !new EmailAddressAttribute().IsValid(credentials.Email))
        {
            return TypedResults.Problem("Enter a valid email address.", statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        var user = new User { UserName = credentials.Email };
        var result = await users.CreateAsync(user, credentials.Password);

        if (!result.Succeeded)
        {
            return TypedResults.Problem(string.Join(' ', result.Errors.Select(error => error.Description)), statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        await signIn.SignInAsync(user, isPersistent: true);

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> LogInAsync(Credentials credentials, SignInManager<User> signIn)
    {
        var result = await signIn.PasswordSignInAsync(credentials.Email, credentials.Password, isPersistent: true, lockoutOnFailure: true);

        // One answer for every failure, so that nobody can find out which emails have an account.
        return result.Succeeded
            ? TypedResults.NoContent()
            : TypedResults.Problem("That email and password don't match, or there were too many tries. Wait 5 minutes and try again.", statusCode: StatusCodes.Status401Unauthorized);
    }

    internal sealed record Credentials(string Email, string Password);

    internal sealed record SignedInUser(string Email);
}
