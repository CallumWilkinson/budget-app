using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// Query: the household's regular bills and pay, with the one due next first.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Says which month it is.</param>
public sealed class ListBills(ILedgerStore ledgers, TimeProvider clock)
{
    public async Task<IReadOnlyList<BillSummary>> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        var today = clock.Today();
        var endOfMonth = new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        var accounts = ledger.Accounts.ToDictionary(account => account.Id, account => account.Name);
        var envelopes = ledger.Envelopes.ToDictionary(envelope => envelope.Id, envelope => envelope.Name);

        return ledger.Bills
            .Select(bill => new BillSummary(bill.Id, bill.Name, bill.Amount, bill.Due, bill.Every, new Money(bill.Amount.Cents * bill.TimesDueBy(endOfMonth)), accounts[bill.AccountId], bill.EnvelopeId is { } envelopeId ? envelopes[envelopeId] : null, bill.AccountId, bill.EnvelopeId, bill.ToAccountId is { } toAccountId ? accounts[toAccountId] : null, bill.ToAccountId))
            .ToList();
    }
}
