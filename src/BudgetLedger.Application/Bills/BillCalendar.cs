using System.Globalization;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Bills;

/// <summary>
/// Query: the household's regular bills and pay as a calendar file (iCalendar, RFC 5545), so that a phone can remind people.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Says when the file was made, which the format asks for.</param>
public sealed class BillCalendar(ILedgerStore ledgers, TimeProvider clock)
{
    private const int _daysInEveryMonth = 28;

    public async Task<string> ExecuteAsync(Guid householdId, CancellationToken cancellationToken)
    {
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        var made = clock.GetUtcNow().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

        string[] lines =
        [
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            "PRODID:-//Budget Ledger//Bills//EN",
            .. ledger.Bills.Where(ledger.HasOpenAccounts).SelectMany(bill => Event(bill, made)),
            "END:VCALENDAR",
        ];

        return string.Concat(lines.Select(line => $"{line}\r\n"));
    }

    private static string[] Event(Bill bill, string made)
    {
        var amount = (bill.Amount.Cents / 100m).ToString("$#,0.00", CultureInfo.InvariantCulture);
        var name = $"{Text(bill.Name)} {Text(amount)}{(bill.ComesIn ? " comes in" : " is due")}";

        return
        [
            "BEGIN:VEVENT",
            $"UID:{bill.Id}@budget-ledger",
            $"DTSTAMP:{made}",
            $"DTSTART;VALUE=DATE:{bill.Due.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}",
            $"RRULE:{Rule(bill)}",
            $"SUMMARY:{name}",
            "TRANSP:TRANSPARENT",
            // 9 in the morning on the day before.
            "BEGIN:VALARM",
            "ACTION:DISPLAY",
            "TRIGGER:-PT15H",
            $"DESCRIPTION:{name}",
            "END:VALARM",
            "END:VEVENT",
        ];
    }

    private static string Rule(Bill bill) => bill.Every switch
    {
        BillFrequency.Weekly => "FREQ=WEEKLY",
        BillFrequency.Fortnightly => "FREQ=WEEKLY;INTERVAL=2",
        BillFrequency.Monthly => $"FREQ=MONTHLY{OrLastDay(bill)}",
        BillFrequency.Quarterly => $"FREQ=MONTHLY;INTERVAL=3{OrLastDay(bill)}",
        BillFrequency.Yearly => $"FREQ=MONTHLY;INTERVAL=12{OrLastDay(bill)}",
        _ => throw new NotSupportedException($"Unknown frequency {bill.Every}."),
    };

    /// <summary>
    /// A calendar leaves out months that don't have the day. This picks the last day a month has, up to that one, as the app does.
    /// </summary>
    /// <param name="bill">The bill.</param>
    private static string OrLastDay(Bill bill)
    {
        var day = bill.FirstDue.Day;

        return day <= _daysInEveryMonth
            ? ""
            : $";BYMONTHDAY={string.Join(',', Enumerable.Range(_daysInEveryMonth, day - _daysInEveryMonth + 1))};BYSETPOS=-1";
    }

    private static string Text(string text) =>
        text.Replace(@"\", @"\\", StringComparison.Ordinal).Replace(";", @"\;", StringComparison.Ordinal).Replace(",", @"\,", StringComparison.Ordinal);
}
