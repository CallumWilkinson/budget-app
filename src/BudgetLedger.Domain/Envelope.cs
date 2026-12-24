namespace BudgetLedger.Domain;

/// <summary>
/// What some of the household's money is for, such as groceries.
/// </summary>
/// <param name="Id">Identifies the envelope in events.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="IsArchived">Whether it is put away, which leaves it at $0 for good.</param>
/// <param name="Goal">What the household wants to put in every month, or $0 for no goal.</param>
/// <param name="Group">What it is shown under, such as "Home", or blank for no group.</param>
public sealed record Envelope(Guid Id, string Name, bool IsArchived = false, Money Goal = default, string Group = "");
