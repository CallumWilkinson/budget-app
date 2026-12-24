using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

/// <summary>
/// A small household to write tests about. Its accounts open on 1 January 2026 and today is 20 February 2026.
/// </summary>
public abstract class LedgerTestBase
{
    protected static readonly DateOnly Today = new(2026, 2, 20);
    protected static readonly DateOnly Tomorrow = new(2026, 2, 21);
    protected static readonly DateOnly OpeningDay = new(2026, 1, 1);
    protected static readonly DateOnly January = new(2026, 1, 1);
    protected static readonly DateOnly February = new(2026, 2, 1);
    protected static readonly DateOnly March = new(2026, 3, 1);

    protected static readonly Guid Everyday = Guid.NewGuid();
    protected static readonly Guid Savings = Guid.NewGuid();
    protected static readonly Guid Groceries = Guid.NewGuid();
    protected static readonly Guid Fun = Guid.NewGuid();
    protected static readonly Guid RentBill = Guid.NewGuid();
    protected static readonly Guid Entry = Guid.NewGuid();

    protected static Money Dollars(decimal dollars) => Money.FromDollars(dollars);

    protected static AccountOpened Opened(Guid accountId, decimal balance) =>
        new(accountId, accountId == Everyday ? "Everyday" : "Savings", Dollars(balance), OpeningDay);

    protected static EnvelopeCreated Created(Guid envelopeId) =>
        new(envelopeId, envelopeId == Groceries ? "Groceries" : "Fun");

    protected static IncomeRecorded Paid(decimal amount, DateOnly date) =>
        new(Guid.NewGuid(), Everyday, Dollars(amount), date, "Pay");

    protected static SpendingRecorded Spent(Guid envelopeId, decimal amount, DateOnly date) =>
        new(Guid.NewGuid(), Everyday, envelopeId, Dollars(amount), date, "Shop");

    protected static MoneyAssigned Assigned(Guid envelopeId, decimal amount, DateOnly month) =>
        new(envelopeId, month, Dollars(amount));

    /// <summary>A $500 bill called Rent, paid from Everyday and Groceries.</summary>
    /// <param name="firstDue">When it is first due.</param>
    /// <param name="every">How often it comes.</param>
    protected static BillAdded Bill(DateOnly firstDue, BillFrequency every) =>
        new(RentBill, "Rent", Everyday, Groceries, Dollars(500m), firstDue, every);

    /// <summary>A $200 transfer called Save, every month from Everyday to Savings.</summary>
    protected static Bill MonthlySaving() =>
        new(RentBill, "Save", Everyday, null, Dollars(200m), February, BillFrequency.Monthly, ToAccountId: Savings);

    protected static void AttemptRefusedAction(Action action)
    {
        try
        {
            action();
        }
        catch (RefusedException)
        {
            // Expected: the test looks at what the refused action left behind.
        }
    }
}
