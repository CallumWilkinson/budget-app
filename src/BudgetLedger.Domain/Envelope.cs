namespace BudgetLedger.Domain;

/// <summary>
/// What some of the household's money is for, such as groceries.
/// </summary>
/// <param name="Id">Identifies the envelope in events.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="IsArchived">Whether it is put away, which keeps it at $0 until it is brought back.</param>
/// <param name="Goal">What the household wants to put in, or $0 for no goal.</param>
/// <param name="GoalBy">The first day of a month, when the goal is to hold that much by its end instead of putting it in every month.</param>
/// <param name="Group">What it is shown under, such as "Home", or blank for no group.</param>
/// <param name="Note">Anything the household wants to remember about it.</param>
/// <param name="IsPinned">Whether it is listed before the others.</param>
public sealed record Envelope(Guid Id, string Name, bool IsArchived = false, Money Goal = default, DateOnly? GoalBy = null, string Group = "", string Note = "", bool IsPinned = false);
