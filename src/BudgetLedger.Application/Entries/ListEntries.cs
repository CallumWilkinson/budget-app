using BudgetLedger.Application.Ledgers;

namespace BudgetLedger.Application.Entries;

/// <summary>
/// Query: a month's entries, newest first, with the names their accounts and envelopes have now.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
public sealed class ListEntries(IEntryReader entries, ILedgerStore ledgers)
{
    public async Task<IReadOnlyList<EntrySummary>> ExecuteAsync(Guid householdId, DateOnly firstOfMonth, CancellationToken cancellationToken)
    {
        var found = await entries.ListAsync(householdId, firstOfMonth, firstOfMonth.AddMonths(1).AddDays(-1), cancellationToken);
        var ledger = await ledgers.LoadAsync(householdId, cancellationToken);
        var accountNames = ledger.Accounts.ToDictionary(account => account.Id, account => account.Name);
        var envelopeNames = ledger.Envelopes.ToDictionary(envelope => envelope.Id, envelope => envelope.Name);

        return found
            .Select(entry => new EntrySummary(
                entry.Id,
                entry.Kind,
                entry.Date,
                entry.Amount,
                entry.Description,
                accountNames[entry.AccountId],
                entry.ToAccountId is { } toAccountId ? accountNames[toAccountId] : null,
                entry.EnvelopeId is { } envelopeId ? envelopeNames[envelopeId] : null))
            .ToList();
    }
}
