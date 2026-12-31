using BudgetLedger.Application.Bills;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Application.Addresses;

internal sealed class BillAddresses(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock)
{
    private readonly BillCommands _commands = new(ledgers, clock);
    private readonly ListBills _list = new(ledgers, clock);
    private readonly LookAhead _ahead = new(ledgers, clock);
    private readonly FindRegularPayments _regular = new(entries, ledgers, clock);
    private readonly BillCalendar _calendar = new(ledgers, clock);

    public IEnumerable<Address> All =>
    [
        Address.Get("bills", asked =>
            Reply.With(_list.ExecuteAsync(asked.HouseholdId, asked.Cancellation))),

        Address.Get("bills/ahead", asked =>
            Reply.With(_ahead.ExecuteAsync(asked.HouseholdId, asked.Cancellation))),

        Address.Get("bills/regular", asked =>
            Reply.With(_regular.ExecuteAsync(asked.HouseholdId, asked.Cancellation))),

        Address.Get("bills/calendar.ics", asked =>
            Reply.WithFile("text/calendar", null, _calendar.ExecuteAsync(asked.HouseholdId, asked.Cancellation))),

        Address.Post<NewBill>("bills", (asked, bill) =>
            Reply.WithId(_commands.AddAsync(asked.HouseholdId, bill.Name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, bill.ToAccountId, asked.Cancellation))),

        Address.Put<ChangedBill>("bills/{id:guid}", (asked, bill) =>
            Reply.WithNothing(_commands.ChangeAsync(asked.HouseholdId, new Bill(asked.Id(), bill.Name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, ToAccountId: bill.ToAccountId), bill.Due, asked.Cancellation))),

        Address.Post<Payment>("bills/{id:guid}/pay", (asked, payment) =>
            Reply.WithNothing(_commands.PayAsync(asked.HouseholdId, asked.Id(), payment.Due, payment.Amount, payment.PaidOn, asked.Cancellation))),

        Address.Post<Skipped>("bills/{id:guid}/skip", (asked, skipped) =>
            Reply.WithNothing(_commands.SkipAsync(asked.HouseholdId, asked.Id(), skipped.Due, asked.Cancellation))),

        Address.Post("bills/{id:guid}/stop", asked =>
            Reply.WithNothing(_commands.StopAsync(asked.HouseholdId, asked.Id(), asked.Cancellation))),
    ];
}
