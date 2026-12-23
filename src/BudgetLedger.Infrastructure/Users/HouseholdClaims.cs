using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BudgetLedger.Infrastructure.Users;

/// <summary>
/// Puts the user's household in their sign-in cookie, so that no request can name a different one.
/// </summary>
/// <param name="users">Identity's user manager.</param>
/// <param name="options">Identity's settings.</param>
public sealed class HouseholdClaims(UserManager<User> users, IOptions<IdentityOptions> options) : UserClaimsPrincipalFactory<User>(users, options)
{
    public const string HouseholdId = "household";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(HouseholdId, user.HouseholdId.ToString()));

        return identity;
    }
}
