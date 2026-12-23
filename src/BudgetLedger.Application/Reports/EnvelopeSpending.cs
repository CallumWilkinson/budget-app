using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

public sealed record EnvelopeSpending(Guid Id, string Name, Money Spent, Money SpentMonthBefore);
