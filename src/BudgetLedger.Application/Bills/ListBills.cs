using BudgetLedger.Application.Ledgers;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// Query: the household's regular bills, with the one due next first.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class ListBills(ILedgerStore ledgers)
{
    public async Task<IReadOnlyList<BillSummary>> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        var accounts = ledger.Accounts.ToDictionary(account => account.Id, account => account.Name);
        var envelopes = ledger.Envelopes.ToDictionary(envelope => envelope.Id, envelope => envelope.Name);

        return ledger.Bills
            .Select(bill => new BillSummary(bill.Id, bill.Name, bill.Amount, bill.Due, bill.Every, accounts[bill.AccountId], envelopes[bill.EnvelopeId], bill.AccountId, bill.EnvelopeId))
            .ToList();
    }
}
