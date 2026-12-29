using BudgetLedger.Domain;

namespace BudgetLedger.Application.Budgets;

/// <summary>
/// The household's budget for one month.
/// </summary>
/// <param name="Unassigned">Money in accounts at the end of the month that is in no envelope.</param>
/// <param name="CanAssign">How much of it isn't already used by a later month.</param>
/// <param name="SameAsLastMonth">What it would take to give each envelope with nothing yet the same as last month.</param>
/// <param name="NeededForGoals">What it would take to bring every envelope to its goal.</param>
/// <param name="Envelopes">Every envelope in use that month, in name order.</param>
/// <param name="IsExample">Whether it is a made-up household's money, which can be cleared.</param>
/// <param name="StartFrom">The account that a bank file made, while nobody has said what is in it.</param>
public sealed record MonthBudget(Money Unassigned, Money CanAssign, Money SameAsLastMonth, Money NeededForGoals, IReadOnlyList<EnvelopeBudget> Envelopes, bool IsExample, UnmatchedAccount? StartFrom);
