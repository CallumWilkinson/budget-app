using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;

namespace BudgetLedger.Application.Addresses;

/// <summary>
/// Everything about a budget that the web app can ask for, in one list, so that the server and the browser version
/// can't drift apart.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="entries">The list of entries.</param>
/// <param name="clock">Says what today is, and makes the IDs.</param>
public sealed class AppAddresses(ILedgerStore ledgers, IEntryReader entries, TimeProvider clock)
{
    public IReadOnlyList<Address> All { get; } =
    [
        .. new AccountAddresses(ledgers, clock).All,
        .. new EnvelopeAddresses(ledgers, clock).All,
        .. new BudgetAddresses(ledgers, clock).All,
        .. new EntryAddresses(ledgers, entries, clock).All,
        .. new BillAddresses(ledgers, entries, clock).All,
        .. new BankFileAddresses(ledgers, entries, clock).All,
        .. new ReportAddresses(ledgers, entries, clock).All,
    ];
}
