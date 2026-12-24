using BudgetLedger.Application.Ledgers;

namespace BudgetLedger.Application.PutAway;

/// <summary>
/// Query: the closed accounts and archived envelopes, which can be brought back.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class ListPutAway(ILedgerStore ledgers)
{
    public async Task<PutAwayList> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);

        return new PutAwayList(
            ledger.Accounts.Where(account => account.IsClosed).Select(account => new PutAwayItem(account.Id, account.Name)).ToList(),
            ledger.Envelopes.Where(envelope => envelope.IsArchived).Select(envelope => new PutAwayItem(envelope.Id, envelope.Name)).ToList());
    }
}
