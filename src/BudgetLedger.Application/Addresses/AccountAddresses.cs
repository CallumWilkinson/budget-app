using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Application.PutAway;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Application.Addresses;

internal sealed class AccountAddresses(ILedgerStore ledgers, TimeProvider clock)
{
    private readonly AccountCommands _commands = new(ledgers, clock);
    private readonly ListAccounts _list = new(ledgers);
    private readonly ListPutAway _putAway = new(ledgers);

    public IEnumerable<Address> All =>
    [
        Address.Get("accounts", asked =>
            Reply.With(_list.ExecuteAsync(asked.HouseholdId, asked.Cancellation))),

        Address.Post<NewAccount>("accounts", (asked, account) =>
            Reply.WithId(_commands.OpenAsync(asked.HouseholdId, account.Name, account.OpeningBalance, account.OpenedOn, asked.Cancellation))),

        Address.Put<Named>("accounts/{id:guid}/name", (asked, renamed) =>
            Reply.WithNothing(_commands.RenameAsync(asked.HouseholdId, asked.Id(), renamed.Name, asked.Cancellation))),

        Address.Put<ActualBalance>("accounts/{id:guid}/balance", (asked, actual) =>
            Reply.WithNothing(_commands.CorrectBalanceAsync(asked.HouseholdId, asked.Id(), actual.Balance, asked.Cancellation))),

        Address.Post<StartingBalance>("accounts/{id:guid}/start", (asked, start) =>
            Reply.WithNothing(_commands.StartFromAsync(asked.HouseholdId, asked.Id(), start.Balance, start.LastDay, asked.Cancellation))),

        Address.Post("accounts/{id:guid}/close", asked =>
            Reply.WithNothing(_commands.CloseAsync(asked.HouseholdId, asked.Id(), asked.Cancellation))),

        Address.Post("accounts/{id:guid}/reopen", asked =>
            Reply.WithNothing(_commands.ReopenAsync(asked.HouseholdId, asked.Id(), asked.Cancellation))),

        Address.Get("put-away", asked =>
            Reply.With(_putAway.ExecuteAsync(asked.HouseholdId, asked.Cancellation))),
    ];
}
