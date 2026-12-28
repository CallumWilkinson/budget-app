using BudgetLedger.Application.Bills;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Local.Routes;

internal sealed class BillRoutes(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock) : IRoutes
{
    private readonly BillCommands _commands = new(ledgers, clock);
    private readonly ListBills _list = new(ledgers, clock);
    private readonly LookAhead _ahead = new(ledgers, clock);
    private readonly FindRegularPayments _regular = new(entries, ledgers, clock);
    private readonly BillCalendar _calendar = new(ledgers, clock);

    public Task<Reply> Answer(LocalRequest request) => (request.Method, request.Path) switch
    {
        ("GET", ["bills"]) => Reply.With(_list.ExecuteAsync(Household.Id, CancellationToken.None)),
        ("GET", ["bills", "ahead"]) => Reply.With(_ahead.ExecuteAsync(Household.Id, CancellationToken.None)),
        ("GET", ["bills", "regular"]) => Reply.With(_regular.ExecuteAsync(Household.Id, CancellationToken.None)),
        ("GET", ["bills", "calendar.ics"]) => Reply.WithFile("text/calendar", _calendar.ExecuteAsync(Household.Id, CancellationToken.None)),
        ("POST", ["bills"]) => Add(request.Body<NewBill>()),
        ("PUT", ["bills", var id]) => Change(LocalRequest.Id(id), request.Body<ChangedBill>()),
        ("POST", ["bills", var id, "pay"]) => Pay(LocalRequest.Id(id), request.Body<Payment>()),
        ("POST", ["bills", var id, "skip"]) => Reply.WithNothing(_commands.SkipAsync(Household.Id, LocalRequest.Id(id), request.Body<Skipped>().Due, CancellationToken.None)),
        ("POST", ["bills", var id, "stop"]) => Reply.WithNothing(_commands.StopAsync(Household.Id, LocalRequest.Id(id), CancellationToken.None)),
        _ => throw new UnknownAddressException(),
    };

    private Task<Reply> Add(NewBill bill) =>
        Reply.WithId(_commands.AddAsync(Household.Id, bill.Name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, bill.ToAccountId, CancellationToken.None));

    private Task<Reply> Change(Guid id, ChangedBill bill) =>
        Reply.WithNothing(_commands.ChangeAsync(Household.Id, new Bill(id, bill.Name, bill.AccountId, bill.EnvelopeId, bill.Amount, bill.FirstDue, bill.Every, ToAccountId: bill.ToAccountId), bill.Due, CancellationToken.None));

    private Task<Reply> Pay(Guid id, Payment payment) =>
        Reply.WithNothing(_commands.PayAsync(Household.Id, id, payment.Due, payment.Amount, payment.PaidOn, CancellationToken.None));
}
