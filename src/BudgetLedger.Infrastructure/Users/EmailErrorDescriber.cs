using Microsoft.AspNetCore.Identity;

namespace BudgetLedger.Infrastructure.Users;

/// <summary>
/// People sign in with their email address, so errors mustn't talk about usernames.
/// </summary>
internal sealed class EmailErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = "That email already has an account. Sign in instead." };

    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = "Enter a valid email address." };
}
