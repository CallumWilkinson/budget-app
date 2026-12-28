using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Bills;
using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Envelopes;
using BudgetLedger.Application.Examples;
using BudgetLedger.Application.LookingBack;
using BudgetLedger.Application.PutAway;
using BudgetLedger.Application.Reports;
using BudgetLedger.Domain;
using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

/// <summary>
/// Runs commands and queries for one household, with the clock stopped at 8 AM on 1 March 2026 in Melbourne,
/// when it is still 28 February in UTC.
/// </summary>
public abstract class ApplicationTestBase
{
    protected static readonly Guid Household = Guid.NewGuid();
    protected static readonly DateOnly FirstOfMarch = new(2026, 3, 1);
    protected static readonly DateOnly February = new(2026, 2, 1);
    protected static readonly DateOnly OpeningDay = new(2026, 1, 1);

    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 2, 28, 21, 0, 0, TimeSpan.Zero));

    private readonly InMemoryLedgerStore _ledgers = new();

    protected ApplicationTestBase()
    {
        Accounts = new AccountCommands(_ledgers, Clock);
        Envelopes = new EnvelopeCommands(_ledgers, Clock);
        Entries = new EntryCommands(_ledgers, Clock);
        Budgets = new BudgetCommands(_ledgers, Clock);
        Bills = new BillCommands(_ledgers, Clock);
    }

    protected IReadOnlyList<LedgerEvent> SavedEvents => _ledgers.EventsOf(Household);

    /// <summary>When the ledger was last rebuilt as of, for checking which events count.</summary>
    protected DateTimeOffset? AskedMoment => _ledgers.AskedMoment;

    protected AccountCommands Accounts { get; }

    protected EnvelopeCommands Envelopes { get; }

    protected EntryCommands Entries { get; }

    protected BudgetCommands Budgets { get; }

    protected BillCommands Bills { get; }

    protected Task<Guid> OpenAccountAsync(string name, decimal balance) =>
        Accounts.OpenAsync(Household, name, Money.FromDollars(balance), OpeningDay, CancellationToken.None);

    protected Task<Guid> CreateEnvelopeAsync(string name) => Envelopes.CreateAsync(Household, name, CancellationToken.None);

    protected Task<IReadOnlyList<AccountAhead>> LookAheadAsync() => new LookAhead(_ledgers, Clock).ExecuteAsync(Household, CancellationToken.None);

    protected Task<IReadOnlyList<RegularPayment>> FindRegularPaymentsAsync(params Entry[] entries) =>
        new FindRegularPayments(new InMemoryEntryReader([.. entries.OrderByDescending(entry => entry.Date)]), _ledgers, Clock).ExecuteAsync(Household, CancellationToken.None);

    protected Task<IReadOnlyList<BillSummary>> ListBillsAsync() => new ListBills(_ledgers, Clock).ExecuteAsync(Household, CancellationToken.None);

    /// <summary>The lines of the calendar file, made at the start of 1 March 2026 in Melbourne.</summary>
    protected async Task<string[]> GetCalendarAsync() =>
        (await new BillCalendar(_ledgers, Clock).ExecuteAsync(Household, CancellationToken.None)).Split("\r\n");

    /// <summary>Tries something, and says why it was refused, or null when it wasn't.</summary>
    /// <param name="action">What to try.</param>
    protected static async Task<string?> AttemptAsync(Func<Task> action)
    {
        try
        {
            await action();

            return null;
        }
        catch (RefusedException refused)
        {
            return refused.Message;
        }
    }

    /// <summary>
    /// Lists the changes of a household to which only these things happened, one a minute since 1970.
    /// </summary>
    /// <param name="history">What happened, oldest first.</param>
    protected static Task<IReadOnlyList<Change>> ListChangesAsync(IReadOnlyList<LedgerEvent> history)
    {
        var ledgers = new InMemoryLedgerStore();
        ledgers.Add(Household, history);

        return new ListChanges(ledgers).ExecuteAsync(Household, CancellationToken.None);
    }

    protected Task<PutAwayList> ListPutAwayAsync() => new ListPutAway(_ledgers).ExecuteAsync(Household, CancellationToken.None);

    protected Task<IReadOnlyList<AccountSummary>> ListAccountsAsync() =>
        new ListAccounts(_ledgers).ExecuteAsync(Household, CancellationToken.None);

    protected Task<MonthBudget> GetMonthBudgetAsync(DateOnly month) =>
        new GetMonthBudget(_ledgers).ExecuteAsync(Household, month, CancellationToken.None);

    protected Task<IReadOnlyList<EntrySummary>> ListEntriesAsync(params Entry[] entries) =>
        new ListEntries(new InMemoryEntryReader(entries), _ledgers).ExecuteAsync(Household, February, FirstOfMarch.AddDays(-1), CancellationToken.None);

    protected Task<string> ExportAsync(params Entry[] entries) =>
        new ExportEntries(new ListEntries(new InMemoryEntryReader(entries), _ledgers)).ExecuteAsync(Household, CancellationToken.None);

    protected Task<IReadOnlyList<EntrySummary>> FindEntriesAsync(string text, params Entry[] entries) =>
        new FindEntries(new ListEntries(new InMemoryEntryReader(entries), _ledgers)).ExecuteAsync(Household, text, CancellationToken.None);

    protected Task<PastDay> LookBackAsync(DateOnly day) => new LookBack(_ledgers, Clock).ExecuteAsync(Household, day, CancellationToken.None);

    protected Task<SpendingReport> GetSpendingReportAsync(DateOnly month, params Entry[] entries) =>
        new GetSpendingReport(new InMemoryEntryReader(entries), _ledgers).ExecuteAsync(Household, month, CancellationToken.None);

    protected Task<YearReport> GetYearReportAsync(DateOnly lastMonth, params Entry[] entries) =>
        new GetSpendingReport(new InMemoryEntryReader(entries), _ledgers).ForYearAsync(Household, lastMonth, CancellationToken.None);

    protected Task<IReadOnlyList<MonthTotal>> GetEnvelopeSpendingAsync(Guid envelopeId, DateOnly month) =>
        new GetSpendingReport(new InMemoryEntryReader(), _ledgers).ForEnvelopeAsync(Household, envelopeId, month, CancellationToken.None);

    protected Task<IReadOnlyList<ImportPreviewRow>> PreviewImportAsync(Guid accountId, string csv, params Entry[] entries) =>
        new PreviewImport(new InMemoryEntryReader(entries), _ledgers, Clock).ExecuteAsync(Household, accountId, csv, moneyOutIsPlus: false, CancellationToken.None);

    protected Task AddExamplesAsync(DateOnly? today = null) =>
        new ExampleCommands(_ledgers, today is { } day ? new FixedClock(new DateTimeOffset(day, TimeOnly.MinValue, TimeSpan.Zero)) : Clock).AddAsync(Household, CancellationToken.None);

    protected Task ClearExamplesAsync() => new ExampleCommands(_ledgers, Clock).ClearAsync(Household, CancellationToken.None);

    protected Task ImportAsync(Guid accountId, params ImportRow[] rows) =>
        new ImportCommand(_ledgers, Clock).ExecuteAsync(Household, accountId, rows, CancellationToken.None);

    /// <summary>Drops in a bank's file, without naming the columns or choosing anything.</summary>
    /// <param name="csv">The file.</param>
    /// <param name="accountId">The account it is for, when that is chosen.</param>
    /// <param name="moneyOutIsPlus">How it shows money out, when that is chosen.</param>
    protected Task<SortedFile> SortFileAsync(string csv, Guid? accountId = null, bool? moneyOutIsPlus = null) =>
        new SortBankFile(Recorded, _ledgers, Clock).ExecuteAsync(Household, accountId, csv, moneyOutIsPlus, CancellationToken.None);

    /// <summary>Sends the same file twice at the same moment.</summary>
    /// <param name="csv">The file.</param>
    /// <param name="accountId">The account it is for, when that is chosen.</param>
    protected Task SortFileTwiceAtOnceAsync(string csv, Guid? accountId = null) =>
        new SortBankFile(new RecordedEntryReader(() => SavedEvents, () => SortFileAsync(csv, accountId)), _ledgers, Clock)
            .ExecuteAsync(Household, accountId, csv, moneyOutIsPlus: null, CancellationToken.None);

    protected Task<ShopList> ListShopsAsync() => new ListShops(Recorded, _ledgers).ExecuteAsync(Household, CancellationToken.None);

    protected Task MoveShopAsync(string shop, string category) =>
        new MoveShop(Recorded, _ledgers, Clock).ExecuteAsync(Household, shop, category, CancellationToken.None);

    /// <summary>What was spent in February, by category.</summary>
    protected async Task<IReadOnlyDictionary<string, Money>> ListSpendingAsync() =>
        (await GetMonthBudgetAsync(February)).Envelopes
            .Where(envelope => envelope.Spent != Money.Zero)
            .ToDictionary(envelope => envelope.Name, envelope => envelope.Spent, StringComparer.Ordinal);

    private RecordedEntryReader Recorded => new(() => SavedEvents);
}
