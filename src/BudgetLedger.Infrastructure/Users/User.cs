namespace BudgetLedger.Infrastructure.Users;

/// <summary>
/// Somebody who can sign in, and the household whose budget they see.
/// </summary>
public sealed class User
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid HouseholdId { get; init; } = Guid.CreateVersion7();

    /// <summary>The email address they sign in with.</summary>
    public string? UserName { get; set; }

    public string? NormalizedUserName { get; set; }

    public string? PasswordHash { get; set; }

    /// <summary>Changes with the password, which signs out every other device.</summary>
    public string? SecurityStamp { get; set; }

    public int AccessFailedCount { get; set; }

    public DateTimeOffset? LockoutEnd { get; set; }

    public bool LockoutEnabled { get; set; }
}
