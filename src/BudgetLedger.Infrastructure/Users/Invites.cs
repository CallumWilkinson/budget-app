using System.Security.Cryptography;
using Marten;
using Microsoft.AspNetCore.DataProtection;

namespace BudgetLedger.Infrastructure.Users;

/// <summary>
/// Lets somebody into a household with a link from a person who is already in it. The invite itself says which household
/// it is for, sealed so that nobody can write or change one, and nothing has to be stored.
/// </summary>
/// <param name="store">The Marten document store.</param>
/// <param name="protection">Seals the invites.</param>
public sealed class Invites(IDocumentStore store, IDataProtectionProvider protection)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private readonly ITimeLimitedDataProtector _seal = protection.CreateProtector("household-invite").ToTimeLimitedDataProtector();

    public async Task<string> CreateAsync(Guid householdId, CancellationToken cancellationToken) =>
        _seal.Protect(Contents(householdId, await PeopleAsync(householdId, cancellationToken)), Lifetime);

    /// <summary>
    /// Finds the household an invite is for. Every invite says how many people were in the household when it was made,
    /// so it stops working as soon as anybody uses one.
    /// shortcut: two people using one link in the same instant would both get in; store used invites if that ever matters.
    /// </summary>
    /// <param name="invite">The invite from the link.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    /// <returns>The household, or null when the invite is wrong, used or older than a week.</returns>
    public async Task<Guid?> HouseholdForAsync(string invite, CancellationToken cancellationToken)
    {
        string contents;

        try
        {
            contents = _seal.Unprotect(invite);
        }
        catch (CryptographicException)
        {
            return null;
        }

        var householdId = Guid.Parse(contents.Split(' ')[0]);

        return string.Equals(contents, Contents(householdId, await PeopleAsync(householdId, cancellationToken)), StringComparison.Ordinal)
            ? householdId
            : null;
    }

    /// <summary>
    /// Finds the email address of everybody in a household, in alphabetical order.
    /// </summary>
    /// <param name="householdId">The household.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    public async Task<IReadOnlyList<string>> PeopleAsync(Guid householdId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();

        return await session.Query<User>()
            .Where(user => user.HouseholdId == householdId)
            .OrderBy(user => user.NormalizedUserName)
            .Select(user => user.UserName!)
            .ToListAsync(cancellationToken);
    }

    private static string Contents(Guid householdId, IReadOnlyList<string> people) => $"{householdId} {people.Count}";
}
