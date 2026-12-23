using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

public sealed record MonthSpending(DateOnly Month, Money Spent);
