using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Accounts;

public sealed class AccountCommands(ILedgerStore ledgers, TimeProvider clock)
{
    public async Task<Guid> OpenAsync(Guid householdId, string name, Money openingBalance, DateOnly openedOn, CancellationToken cancellationToken)
    {
        var id = clock.NewId();
        await ledgers.ChangeAsync(householdId, ledger => ledger.OpenAccount(id, name, openingBalance, openedOn, clock.Today()), cancellationToken);

        return id;
    }

    public Task RenameAsync(Guid householdId, Guid accountId, string name, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.RenameAccount(accountId, name), cancellationToken);

    public Task CorrectBalanceAsync(Guid householdId, Guid accountId, Money actualBalance, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.CorrectBalance(clock.NewId(), accountId, actualBalance, clock.Today()), cancellationToken);

    public Task StartFromAsync(Guid householdId, Guid accountId, Money balance, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.StartFrom(clock.NewId(), accountId, balance, clock.Today()), cancellationToken);

    public Task CloseAsync(Guid householdId, Guid accountId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.CloseAccount(accountId), cancellationToken);

    public Task ReopenAsync(Guid householdId, Guid accountId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.ReopenAccount(accountId), cancellationToken);
}
