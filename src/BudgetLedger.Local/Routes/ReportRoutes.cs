using System.Globalization;
using BudgetLedger.Application;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Application.LookingBack;
using BudgetLedger.Application.Reports;

namespace BudgetLedger.Local.Routes;

internal sealed class ReportRoutes(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock) : IRoutes
{
    private readonly GetSpendingReport _spending = new(entries, ledgers);
    private readonly LookBack _lookBack = new(ledgers, clock);
    private readonly ListChanges _changes = new(ledgers);

    public Task<Reply> Answer(LocalRequest request) => (request.Method, request.Path) switch
    {
        ("GET", ["spending", var month]) => Reply.With(_spending.ExecuteAsync(Household.Id, Month.FirstDayOf(month), CancellationToken.None)),
        ("GET", ["spending", var month, var envelopeId]) => Reply.With(_spending.ForEnvelopeAsync(Household.Id, LocalRequest.Id(envelopeId), Month.FirstDayOf(month), CancellationToken.None)),
        ("GET", ["years", var lastMonth]) => Reply.With(_spending.ForYearAsync(Household.Id, Month.FirstDayOf(lastMonth), CancellationToken.None)),
        ("GET", ["history", var day]) => Reply.With(_lookBack.ExecuteAsync(Household.Id, DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture), CancellationToken.None)),
        ("GET", ["changes"]) => Reply.With(_changes.ExecuteAsync(Household.Id, CancellationToken.None)),
        _ => throw new UnknownAddressException(),
    };
}
