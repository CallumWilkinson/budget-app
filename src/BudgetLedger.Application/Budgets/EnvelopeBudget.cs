using BudgetLedger.Domain;

namespace BudgetLedger.Application.Budgets;

/// <summary>
/// One envelope in one month.
/// </summary>
/// <param name="Id">Identifies the envelope.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="CarriedOver">What was left at the end of the month before; negative for a shortfall.</param>
/// <param name="Assigned">What was put in this month, less what was taken out.</param>
/// <param name="Spent">What was spent this month, less refunds.</param>
/// <param name="Left">What it holds at the end of the month: carried over + assigned - spent.</param>
/// <param name="CanTake">What can still be taken back or moved out without leaving a later month short.</param>
/// <param name="IsArchived">Whether it is put away, so it can only be looked at.</param>
/// <param name="Goal">What the household wants to put in, or $0 for no goal.</param>
/// <param name="GoalBy">The first day of a month, when the goal is to hold that much by its end instead of putting it in every month.</param>
/// <param name="Needs">What it still needs this month to reach the goal.</param>
/// <param name="Group">What it is shown under, or blank for no group.</param>
/// <param name="Note">Anything the household wants to remember about it.</param>
/// <param name="IsPinned">Whether it is listed before the others.</param>
public sealed record EnvelopeBudget(Guid Id, string Name, Money CarriedOver, Money Assigned, Money Spent, Money Left, Money CanTake, bool IsArchived, Money Goal, DateOnly? GoalBy, Money Needs, string Group, string Note, bool IsPinned);
