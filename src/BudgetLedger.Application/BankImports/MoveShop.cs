using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Command: put everything that was ever spent at one shop in another envelope. The next file follows by itself,
/// because a shop goes where it went last time.
/// </summary>
/// <param name="entries">The list of entries.</param>
/// <param name="ledgers">Where ledgers are kept.</param>
/// <param name="clock">Says what today is, and makes the IDs.</param>
public sealed class MoveShop(IEntryReader entries, ILedgerStore ledgers, TimeProvider clock)
{
    /// <summary>
    /// Moves a shop's spending.
    /// </summary>
    /// <param name="householdId">Whose ledger to change.</param>
    /// <param name="shop">The shop's name, as it was listed.</param>
    /// <param name="category">The name of the envelope, which this makes when there is none.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    /// <exception cref="RefusedException">The shop has no spending that can move.</exception>
    public async Task ExecuteAsync(Guid householdId, string shop, string category, CancellationToken cancellationToken)
    {
        var recorded = await entries.ListAsync(householdId, DateOnly.MinValue, DateOnly.MaxValue, cancellationToken);
        var visits = recorded
            .Where(entry => entry.EnvelopeId is not null && Shop.Of(entry.Description).Name.Equals(shop, StringComparison.Ordinal))
            .Reverse()
            .ToList();

        await ledgers.ChangeAsync(
            householdId,
            ledger =>
            {
                var moving = visits.Where(CanMove(ledger)).ToList();

                if (moving.Count == 0)
                {
                    throw new RefusedException("Nothing was spent there that can still move.");
                }

                var group = Shop.Categories.FirstOrDefault(each => each.Name.Equals(category, StringComparison.OrdinalIgnoreCase))?.Group ?? "";
                var envelope = SortBankFile.EnvelopeFor(ledger, new Category(category, group, [], []), clock);

                foreach (var entry in moving.Where(entry => entry.EnvelopeId != envelope))
                {
                    Move(ledger, entry, envelope);
                }
            },
            cancellationToken);
    }

    /// <summary>
    /// Whether an entry moves with its shop. The ones that don't say nothing about where the shop belongs now.
    /// </summary>
    /// <param name="ledger">The household's ledger.</param>
    internal static Func<Entry, bool> CanMove(Ledger ledger)
    {
        var closed = ledger.Accounts.Where(account => account.IsClosed).Select(account => account.Id)
            .Concat(ledger.Envelopes.Where(envelope => envelope.IsArchived).Select(envelope => envelope.Id))
            .ToHashSet();

        // The parts of a split purchase were put where they are by hand.
        return entry => entry.SplitId is null && !closed.Contains(entry.AccountId) && !closed.Contains(entry.EnvelopeId!.Value);
    }

    private void Move(Ledger ledger, Entry entry, Guid envelopeId)
    {
        ledger.UndoEntry(entry.Id);

        if (entry.Kind is EntryKind.Refund)
        {
            ledger.RecordRefund(clock.NewId(), entry.AccountId, envelopeId, entry.Amount, entry.Date, entry.Description, clock.Today());
        }
        else
        {
            ledger.RecordSpending(clock.NewId(), entry.AccountId, envelopeId, entry.Amount, entry.Date, entry.Description, clock.Today());
        }
    }
}
