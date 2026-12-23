using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

public sealed class BillCommands(ILedgerStore ledgers, TimeProvider clock)
{
    public async Task<Guid> AddAsync(Guid householdId, string name, Guid accountId, Guid envelopeId, Money amount, DateOnly firstDue, BillFrequency every, CancellationToken cancellationToken)
    {
        var id = clock.NewId();
        await ledgers.ChangeAsync(householdId, ledger => ledger.AddBill(id, name, accountId, envelopeId, amount, firstDue, every, clock.Today()), cancellationToken);

        return id;
    }

    public Task PayAsync(Guid householdId, Guid billId, DateOnly due, Money amount, DateOnly paidOn, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.PayBill(clock.NewId(), billId, due, amount, paidOn, clock.Today()), cancellationToken);

    public Task SkipAsync(Guid householdId, Guid billId, DateOnly due, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.SkipBill(billId, due, clock.Today()), cancellationToken);

    public Task StopAsync(Guid householdId, Guid billId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.StopBill(billId), cancellationToken);
}
