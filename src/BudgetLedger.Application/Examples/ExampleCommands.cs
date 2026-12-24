using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Examples;

/// <summary>
/// Commands: fill an empty budget with a made-up household's last three months, for looking around, and empty it again.
/// </summary>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Says what today is, and makes the IDs.</param>
public sealed class ExampleCommands(ILedgerStore ledgers, TimeProvider clock)
{
    private const int _months = 3;

    private static readonly (int Day, string Name)[] PayDays = [(1, "Pay on the 1st"), (15, "Pay on the 15th")];

    private static readonly Money Pay = Money.FromDollars(2450m);

    private static readonly (string Name, string Group, Money EachMonth)[] Envelopes =
    [
        ("Rent", "Home", Money.FromDollars(2100m)),
        ("Groceries", "Day to day", Money.FromDollars(620m)),
        ("Eating out", "Day to day", Money.FromDollars(180m)),
        ("Transport", "Day to day", Money.FromDollars(140m)),
        ("Phone and internet", "Home", Money.FromDollars(95m)),
        ("Holiday", "Savings goals", Money.FromDollars(500m)),
        ("Emergency fund", "Savings goals", Money.FromDollars(900m)),
    ];

    /// <summary>Eating out costs more each month, and is overspent from the 20th of this one, to show what that looks like.</summary>
    private static readonly ExampleSpending[] Spending =
    [
        new(1, "Rent", Money.FromDollars(2100m), Money.Zero, "Rent"),
        new(2, "Groceries", Money.FromDollars(142.35m), Money.FromDollars(4.20m), "Supermarket"),
        new(3, "Transport", Money.FromDollars(50m), Money.Zero, "Myki top-up"),
        new(5, "Eating out", Money.FromDollars(38.50m), Money.FromDollars(6m), "Thai takeaway"),
        new(8, "Phone and internet", Money.FromDollars(95m), Money.Zero, "Phone and internet"),
        new(9, "Groceries", Money.FromDollars(128.90m), Money.FromDollars(7.15m), "Supermarket"),
        new(12, "Eating out", Money.FromDollars(24m), Money.FromDollars(9.50m), "Brunch"),
        new(16, "Groceries", Money.FromDollars(151.20m), Money.FromDollars(2.60m), "Supermarket"),
        new(18, "Transport", Money.FromDollars(64.75m), Money.FromDollars(3.10m), "Petrol"),
        new(20, "Eating out", Money.FromDollars(71m), Money.FromDollars(18m), "Dinner with friends"),
        new(23, "Groceries", Money.FromDollars(133.05m), Money.FromDollars(5.45m), "Supermarket"),
        new(27, "Eating out", Money.FromDollars(19.80m), Money.FromDollars(2m), "Coffee and cake"),
    ];

    /// <summary>The spending that is the same every month.</summary>
    private static readonly string[] Bills = ["Rent", "Phone and internet"];

    public Task AddAsync(Guid householdId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(
            householdId,
            ledger =>
            {
                ledger.StartExample();
                Fill(ledger, clock.Today());
            },
            cancellationToken);

    public Task ClearAsync(Guid householdId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.ClearExample(), cancellationToken);

    private void Fill(Ledger ledger, DateOnly today)
    {
        var firstMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(1 - _months);
        var everyday = clock.NewId();
        var savings = clock.NewId();
        ledger.OpenAccount(everyday, "Everyday", Money.FromDollars(850m), firstMonth, today);
        ledger.OpenAccount(savings, "Savings", Money.FromDollars(1200m), firstMonth, today);
        var envelopes = Envelopes.ToDictionary(envelope => envelope.Name, _ => clock.NewId(), StringComparer.Ordinal);

        foreach (var (name, group, _) in Envelopes)
        {
            ledger.CreateEnvelope(envelopes[name], name);
            ledger.GroupEnvelope(envelopes[name], group);
        }

        ledger.SetGoal(envelopes["Holiday"], Money.FromDollars(3000m), today.AddMonths(6), today);

        for (var count = 0; count < _months; count++)
        {
            var month = firstMonth.AddMonths(count);

            foreach (var payDay in PayDays.Select(pay => month.AddDays(pay.Day - 1)).Where(date => date <= today))
            {
                ledger.RecordIncome(clock.NewId(), everyday, Pay, payDay, "Pay", today);
            }

            foreach (var (name, _, eachMonth) in Envelopes)
            {
                ledger.Assign(envelopes[name], month, eachMonth, today);
            }

            foreach (var spending in Spending.Where(spending => month.AddDays(spending.Day - 1) <= today))
            {
                var amount = new Money(spending.Amount.Cents + (count * spending.Rise.Cents));
                ledger.RecordSpending(clock.NewId(), everyday, envelopes[spending.Envelope], amount, month.AddDays(spending.Day - 1), spending.Description, today);
            }
        }

        foreach (var bill in Spending.Where(spending => Bills.Contains(spending.Description, StringComparer.Ordinal)))
        {
            AddMonthly(ledger, bill.Day, bill.Description, everyday, envelopes[bill.Envelope], bill.Amount, today);
        }

        foreach (var (day, name) in PayDays)
        {
            AddMonthly(ledger, day, name, everyday, null, Pay, today);
        }
    }

    private void AddMonthly(Ledger ledger, int day, string name, Guid accountId, Guid? envelopeId, Money amount, DateOnly today)
    {
        var thisMonth = new DateOnly(today.Year, today.Month, day);
        var due = thisMonth <= today ? thisMonth.AddMonths(1) : thisMonth;
        ledger.AddBill(new Bill(clock.NewId(), name, accountId, envelopeId, amount, due, BillFrequency.Monthly), today);
    }
}
