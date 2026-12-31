using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using BudgetLedger.Application;
using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Bills;
using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.LookingBack;
using BudgetLedger.Application.PutAway;
using BudgetLedger.Application.Reports;
using BudgetLedger.Domain.Events;
using static BudgetLedger.Application.Requests;

namespace BudgetLedger.Local;

/// <summary>
/// Reads and writes everything that goes in or out as JSON. The types are listed because the browser download leaves
/// out code that nothing names. A type that is missing here fails the test that asks for it.
/// </summary>
[JsonSerializable(typeof(Refusal))]
[JsonSerializable(typeof(SavedLine))]
[JsonSerializable(typeof(Named))]
[JsonSerializable(typeof(NewAccount))]
[JsonSerializable(typeof(ActualBalance))]
[JsonSerializable(typeof(StartingBalance))]
[JsonSerializable(typeof(NewBill))]
[JsonSerializable(typeof(ChangedBill))]
[JsonSerializable(typeof(Payment))]
[JsonSerializable(typeof(Skipped))]
[JsonSerializable(typeof(EnvelopeAmount))]
[JsonSerializable(typeof(EnvelopeAmounts))]
[JsonSerializable(typeof(MoveAmount))]
[JsonSerializable(typeof(NewIncome))]
[JsonSerializable(typeof(NewSpending))]
[JsonSerializable(typeof(SplitPurchase))]
[JsonSerializable(typeof(NewTransfer))]
[JsonSerializable(typeof(NewEnvelopes))]
[JsonSerializable(typeof(NewGoal))]
[JsonSerializable(typeof(BankCsv))]
[JsonSerializable(typeof(ChosenRows))]
[JsonSerializable(typeof(FileToSort))]
[JsonSerializable(typeof(SortedShop))]
[JsonSerializable(typeof(Created))]
[JsonSerializable(typeof(PutAwayList))]
[JsonSerializable(typeof(IReadOnlyList<AccountSummary>))]
[JsonSerializable(typeof(IReadOnlyList<EntrySummary>))]
[JsonSerializable(typeof(MonthBudget))]
[JsonSerializable(typeof(IReadOnlyList<BillSummary>))]
[JsonSerializable(typeof(IReadOnlyList<Change>))]
[JsonSerializable(typeof(IReadOnlyList<AccountAhead>))]
[JsonSerializable(typeof(PastDay))]
[JsonSerializable(typeof(SpendingReport))]
[JsonSerializable(typeof(IReadOnlyList<ImportPreviewRow>))]
[JsonSerializable(typeof(SortedFile))]
[JsonSerializable(typeof(ShopList))]
[JsonSerializable(typeof(IReadOnlyList<RegularPayment>))]
[JsonSerializable(typeof(YearReport))]
[JsonSerializable(typeof(IReadOnlyList<MonthTotal>))]
[JsonSerializable(typeof(AccountClosed))]
[JsonSerializable(typeof(AccountOpened))]
[JsonSerializable(typeof(AccountRenamed))]
[JsonSerializable(typeof(AccountReopened))]
[JsonSerializable(typeof(BalanceCorrected))]
[JsonSerializable(typeof(BillAdded))]
[JsonSerializable(typeof(BillChanged))]
[JsonSerializable(typeof(BillPaid))]
[JsonSerializable(typeof(BillSkipped))]
[JsonSerializable(typeof(BillStopped))]
[JsonSerializable(typeof(BudgetCleared))]
[JsonSerializable(typeof(EntryUndone))]
[JsonSerializable(typeof(EnvelopeArchived))]
[JsonSerializable(typeof(EnvelopeCreated))]
[JsonSerializable(typeof(EnvelopeGoalSet))]
[JsonSerializable(typeof(EnvelopeGrouped))]
[JsonSerializable(typeof(EnvelopeNoted))]
[JsonSerializable(typeof(EnvelopePinned))]
[JsonSerializable(typeof(EnvelopeRenamed))]
[JsonSerializable(typeof(EnvelopeRestored))]
[JsonSerializable(typeof(ExampleStarted))]
[JsonSerializable(typeof(IncomeRecorded))]
[JsonSerializable(typeof(MoneyAssigned))]
[JsonSerializable(typeof(MoneyMoved))]
[JsonSerializable(typeof(MoneyTakenBack))]
[JsonSerializable(typeof(RefundRecorded))]
[JsonSerializable(typeof(SpendingRecorded))]
[JsonSerializable(typeof(TransferRecorded))]
internal sealed partial class LocalJson : JsonSerializerContext
{
    private static readonly JsonSerializerOptions Web = CreateOptions();
    private static readonly JsonSerializerOptions Saved = CreateSavedOptions();

    /// <summary>Reads something that was sent, or a saved line.</summary>
    /// <typeparam name="T">What it should be.</typeparam>
    /// <param name="json">The text to read.</param>
    /// <exception cref="JsonException">It isn't that.</exception>
    public static T Read<T>(string json) =>
        JsonSerializer.Deserialize(json, (JsonTypeInfo<T>)Web.GetTypeInfo(typeof(T))) ?? throw new JsonException("There is nothing there.");

    /// <summary>Reads what happened from a saved line.</summary>
    /// <param name="json">What was saved.</param>
    /// <param name="type">The event it should be.</param>
    /// <exception cref="JsonException">It isn't that, or it has something that this version doesn't know.</exception>
    public static object ReadSaved(JsonElement json, Type type) =>
        json.Deserialize(Saved.GetTypeInfo(type)) ?? throw new JsonException("There is nothing there.");

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, (JsonTypeInfo<T>)Web.GetTypeInfo(typeof(T)));

    public static JsonElement WriteElement(object value) => JsonSerializer.SerializeToElement(value, Web.GetTypeInfo(value.GetType()));

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            // The same as ASP.NET Core: letters such as é stay readable, because this never goes inside a page.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            TypeInfoResolver = new LocalJson(),
        };
        WebJson.Configure(options);

        return options;
    }

    /// <summary>Leaving out what a newer version saved could change what the money means, so these refuse it.</summary>
    private static JsonSerializerOptions CreateSavedOptions()
    {
        var options = new JsonSerializerOptions(Web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        // Before the usual one, which also takes a number that means nothing.
        options.Converters.Insert(0, new JsonStringEnumConverter(allowIntegerValues: false));

        return options;
    }
}
