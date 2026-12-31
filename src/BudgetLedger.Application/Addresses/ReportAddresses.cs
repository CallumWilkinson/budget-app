using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Application.LookingBack;
using BudgetLedger.Application.Reports;

namespace BudgetLedger.Application.Addresses;

internal sealed class ReportAddresses(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock)
{
    private readonly GetSpendingReport _spending = new(entries, ledgers);
    private readonly LookBack _lookBack = new(ledgers, clock);
    private readonly ListChanges _changes = new(ledgers);

    public IEnumerable<Address> All =>
    [
        Address.Get("spending/{month}", asked =>
            Reply.With(_spending.ExecuteAsync(asked.HouseholdId, asked.Month(), asked.Cancellation))),

        Address.Get("spending/{month}/{envelopeId:guid}", asked =>
            Reply.With(_spending.ForEnvelopeAsync(asked.HouseholdId, asked.Id("envelopeId"), asked.Month(), asked.Cancellation))),

        Address.Get("years/{lastMonth}", asked =>
            Reply.With(_spending.ForYearAsync(asked.HouseholdId, asked.Month("lastMonth"), asked.Cancellation))),

        Address.Get("history/{day}", asked =>
            Reply.With(_lookBack.ExecuteAsync(asked.HouseholdId, asked.Day("day"), asked.Cancellation))),

        Address.Get("changes", asked =>
            Reply.With(_changes.ExecuteAsync(asked.HouseholdId, asked.Cancellation))),
    ];
}
