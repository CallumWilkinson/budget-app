namespace BudgetLedger.Application.PutAway;

public sealed record PutAwayList(IReadOnlyList<PutAwayItem> Accounts, IReadOnlyList<PutAwayItem> Envelopes);
