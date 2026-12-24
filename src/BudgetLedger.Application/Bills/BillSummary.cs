using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

public sealed record BillSummary(Guid Id, string Name, Money Amount, DateOnly Due, BillFrequency Every, string Account, string Envelope, Guid AccountId, Guid EnvelopeId);
