using BudgetLedger.Domain.Events;

namespace BudgetLedger.Application.Tests;

public sealed class PutAwayTests : ApplicationTestBase
{
    [Fact]
    public async Task Given_ThingsInUseAndPutAway_When_Listed_Then_OnlyThosePutAwayShow()
    {
        // Given
        await OpenAccountAsync("Everyday", 0m);
        await CreateEnvelopeAsync("Food");
        await Accounts.CloseAsync(Household, await OpenAccountAsync("Old card", 0m), CancellationToken.None);
        await Envelopes.ArchiveAsync(Household, await CreateEnvelopeAsync("Wedding"), CancellationToken.None);

        // When
        var putAway = await ListPutAwayAsync();

        // Then
        putAway.Accounts.Concat(putAway.Envelopes).Select(item => item.Name).Should().Equal("Old card", "Wedding");
    }

    [Fact]
    public async Task Given_AClosedAccountAndAnArchivedEnvelope_When_BroughtBack_Then_ItIsSaved()
    {
        // Given
        var account = await OpenAccountAsync("Old card", 0m);
        var envelope = await CreateEnvelopeAsync("Wedding");
        await Accounts.CloseAsync(Household, account, CancellationToken.None);
        await Envelopes.ArchiveAsync(Household, envelope, CancellationToken.None);

        // When
        await Accounts.ReopenAsync(Household, account, CancellationToken.None);
        await Envelopes.RestoreAsync(Household, envelope, CancellationToken.None);

        // Then
        SavedEvents.TakeLast(2).Should().Equal(new AccountReopened(account), new EnvelopeRestored(envelope));
    }
}
