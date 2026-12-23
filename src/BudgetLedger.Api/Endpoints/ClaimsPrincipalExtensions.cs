using System.Security.Claims;
using BudgetLedger.Infrastructure.Users;

namespace BudgetLedger.Api.Endpoints;

internal static class ClaimsPrincipalExtensions
{
    public static Guid HouseholdId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(HouseholdClaims.HouseholdId)!);
}
