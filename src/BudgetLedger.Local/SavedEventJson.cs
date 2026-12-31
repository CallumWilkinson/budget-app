using System.Text.Json;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Local;

/// <summary>
/// Writes each saved event as one line of text, which is also what a backup holds.
/// An event's class name is saved with it, so the classes can't be renamed.
/// </summary>
internal static class SavedEventJson
{
    public static readonly IReadOnlyDictionary<string, Type> Types = new[]
    {
        typeof(AccountClosed),
        typeof(AccountOpened),
        typeof(AccountRenamed),
        typeof(AccountReopened),
        typeof(BalanceCorrected),
        typeof(BillAdded),
        typeof(BillChanged),
        typeof(BillPaid),
        typeof(BillSkipped),
        typeof(BillStopped),
        typeof(BudgetCleared),
        typeof(EntryUndone),
        typeof(EnvelopeArchived),
        typeof(EnvelopeCreated),
        typeof(EnvelopeGoalSet),
        typeof(EnvelopeGrouped),
        typeof(EnvelopeNoted),
        typeof(EnvelopePinned),
        typeof(EnvelopeRenamed),
        typeof(EnvelopeRestored),
        typeof(ExampleStarted),
        typeof(IncomeRecorded),
        typeof(MoneyAssigned),
        typeof(MoneyMoved),
        typeof(MoneyTakenBack),
        typeof(RefundRecorded),
        typeof(SpendingRecorded),
        typeof(TransferRecorded),
    }.ToDictionary(type => type.Name, StringComparer.Ordinal);

    public static string Write(SavedEvent saved) =>
        LocalJson.Write(new SavedLine(saved.SavedAt, saved.Event.GetType().Name, LocalJson.WriteElement(saved.Event)), typeof(SavedLine));

    public static SavedEvent Read(string text)
    {
        var line = (SavedLine)LocalJson.Read(text, typeof(SavedLine));
        var type = Types.GetValueOrDefault(line.Type) ?? throw new JsonException($"There is no event called {line.Type}.");

        return new SavedEvent(line.SavedAt, (LedgerEvent)LocalJson.ReadSaved(line.Event, type), By: null);
    }
}
