using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Envelopes;

public sealed class EnvelopeCommands(ILedgerStore ledgers, TimeProvider clock)
{
    private const int _mostAtOnce = 50;

    public async Task<Guid> CreateAsync(Guid householdId, string name, CancellationToken cancellationToken)
    {
        var id = clock.NewId();
        await ledgers.ChangeAsync(householdId, ledger => ledger.CreateEnvelope(id, name), cancellationToken);

        return id;
    }

    /// <summary>
    /// Creates every envelope or, if any is refused, none of them.
    /// </summary>
    /// <param name="householdId">Whose ledger to change.</param>
    /// <param name="envelopes">What to create.</param>
    /// <param name="cancellationToken">Stops the work when the request is abandoned.</param>
    /// <exception cref="RefusedException">There are too many envelopes, or one breaks a rule.</exception>
    public Task CreateManyAsync(Guid householdId, IReadOnlyList<NewEnvelope> envelopes, CancellationToken cancellationToken)
    {
        if (envelopes.Count > _mostAtOnce)
        {
            throw new RefusedException($"You can create up to {_mostAtOnce} envelopes at a time.");
        }

        return ledgers.ChangeAsync(
            householdId,
            ledger =>
            {
                foreach (var (name, group) in envelopes)
                {
                    var id = clock.NewId();
                    ledger.CreateEnvelope(id, name);
                    ledger.GroupEnvelope(id, group);
                }
            },
            cancellationToken);
    }

    public Task RenameAsync(Guid householdId, Guid envelopeId, string name, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.RenameEnvelope(envelopeId, name), cancellationToken);

    public Task SetGoalAsync(Guid householdId, Guid envelopeId, Money goal, DateOnly? by, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.SetGoal(envelopeId, goal, by, clock.Today()), cancellationToken);

    public Task NoteAsync(Guid householdId, Guid envelopeId, string note, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.NoteEnvelope(envelopeId, note), cancellationToken);

    public Task PinAsync(Guid householdId, Guid envelopeId, bool isPinned, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.PinEnvelope(envelopeId, isPinned), cancellationToken);

    public Task GroupAsync(Guid householdId, Guid envelopeId, string group, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.GroupEnvelope(envelopeId, group), cancellationToken);

    public Task ArchiveAsync(Guid householdId, Guid envelopeId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.ArchiveEnvelope(envelopeId, clock.Today()), cancellationToken);

    public Task RestoreAsync(Guid householdId, Guid envelopeId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.RestoreEnvelope(envelopeId), cancellationToken);
}
