using BudgetLedger.Application.Ledgers;
using BudgetLedger.Domain;

namespace BudgetLedger.Application.Envelopes;

public sealed class EnvelopeCommands(ILedgerStore ledgers, TimeProvider clock)
{
    public async Task<Guid> CreateAsync(Guid householdId, string name, CancellationToken cancellationToken)
    {
        var id = clock.NewId();
        await ledgers.ChangeAsync(householdId, ledger => ledger.CreateEnvelope(id, name), cancellationToken);

        return id;
    }

    public Task RenameAsync(Guid householdId, Guid envelopeId, string name, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.RenameEnvelope(envelopeId, name), cancellationToken);

    public Task SetGoalAsync(Guid householdId, Guid envelopeId, Money goal, DateOnly? by, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.SetGoal(envelopeId, goal, by, clock.Today()), cancellationToken);

    public Task GroupAsync(Guid householdId, Guid envelopeId, string group, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.GroupEnvelope(envelopeId, group), cancellationToken);

    public Task ArchiveAsync(Guid householdId, Guid envelopeId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.ArchiveEnvelope(envelopeId, clock.Today()), cancellationToken);

    public Task RestoreAsync(Guid householdId, Guid envelopeId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.RestoreEnvelope(envelopeId), cancellationToken);
}
