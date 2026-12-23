using BudgetLedger.Application.Ledgers;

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

    public Task ArchiveAsync(Guid householdId, Guid envelopeId, CancellationToken cancellationToken) =>
        ledgers.ChangeAsync(householdId, ledger => ledger.ArchiveEnvelope(envelopeId, clock.Today()), cancellationToken);
}
