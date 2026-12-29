using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Envelopes;
using BudgetLedger.Domain;

namespace BudgetLedger.Application;

/// <summary>
/// What the web app sends with each change. The server and the browser version both read these, so they can't drift apart.
/// </summary>
public static class Requests
{
    public sealed record Named(string Name);

    public sealed record NewAccount(string Name, Money OpeningBalance, DateOnly OpenedOn);

    public sealed record ActualBalance(Money Balance);

    public sealed record StartingBalance(Money Balance, DateOnly LastDay);

    public sealed record NewBill(string Name, Guid AccountId, Guid? EnvelopeId, Money Amount, DateOnly FirstDue, BillFrequency Every, Guid? ToAccountId);

    public sealed record ChangedBill(DateOnly Due, string Name, Guid AccountId, Guid? EnvelopeId, Money Amount, DateOnly FirstDue, BillFrequency Every, Guid? ToAccountId);

    public sealed record Payment(DateOnly Due, Money Amount, DateOnly PaidOn);

    public sealed record Skipped(DateOnly Due);

    public sealed record EnvelopeAmount(Guid EnvelopeId, Money Amount);

    public sealed record EnvelopeAmounts(IReadOnlyList<EnvelopeAmount?> Envelopes);

    public sealed record MoveAmount(Guid FromEnvelopeId, Guid ToEnvelopeId, Money Amount);

    public sealed record NewIncome(Guid AccountId, Money Amount, DateOnly Date, string Description, Guid? Replaces = null);

    public sealed record NewSpending(Guid AccountId, Guid EnvelopeId, Money Amount, DateOnly Date, string Description, Guid? Replaces = null);

    public sealed record SplitPurchase(Guid AccountId, DateOnly Date, string Description, IReadOnlyList<SplitPart?> Parts);

    public sealed record NewTransfer(Guid FromAccountId, Guid ToAccountId, Money Amount, DateOnly Date, string Description, Guid? Replaces = null);

    public sealed record NewEnvelopes(IReadOnlyList<NewEnvelope?> Envelopes);

    public sealed record Note(string Text);

    public sealed record Pin(bool IsPinned);

    public sealed record NewGoal(Money Goal, DateOnly? By);

    public sealed record BankCsv(string Csv, bool MoneyOutIsPlus = false);

    public sealed record FileToSort(string Csv, bool? MoneyOutIsPlus = null, Guid? AccountId = null);

    public sealed record SortedShop(string Shop, string Category);

    public sealed record ChosenRows(IReadOnlyList<ImportRow?> Rows);
}
