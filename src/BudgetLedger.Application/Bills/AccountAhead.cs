using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// What an account's regular bills and pay will do to its balance, if nothing else happens.
/// </summary>
/// <param name="Id">Identifies the account.</param>
/// <param name="Name">What the household calls it.</param>
/// <param name="Balance">What it holds now.</param>
/// <param name="ComingUp">What is due, soonest first.</param>
public sealed record AccountAhead(Guid Id, string Name, Money Balance, IReadOnlyList<ComingUp> ComingUp);
