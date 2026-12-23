using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

/// <summary>
/// What was spent from one envelope, less refunds.
/// </summary>
/// <param name="Id">The envelope.</param>
/// <param name="Name">What it is called now.</param>
/// <param name="Spent">What was spent in the month or year asked for.</param>
/// <param name="SpentBefore">What was spent in the month or year before that.</param>
public sealed record EnvelopeSpending(Guid Id, string Name, Money Spent, Money SpentBefore);
