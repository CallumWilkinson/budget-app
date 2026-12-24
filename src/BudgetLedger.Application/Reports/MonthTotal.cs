using BudgetLedger.Domain;

namespace BudgetLedger.Application.Reports;

public sealed record MonthTotal(DateOnly Month, Money Total);
