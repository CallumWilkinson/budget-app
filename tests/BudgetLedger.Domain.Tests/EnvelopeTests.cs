using BudgetLedger.Domain.Events;

namespace BudgetLedger.Domain.Tests;

public sealed class EnvelopeTests : LedgerTestBase
{
    [Fact]
    public void Given_NoEnvelopes_When_OneIsCreated_Then_ItIsListedWithATidyName()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        ledger.CreateEnvelope(Groceries, " Groceries ");

        // Then
        ledger.Envelopes.Should().Equal(new Envelope(Groceries, "Groceries"));
    }

    [Theory]
    [InlineData(" Home ", "Home")]
    [InlineData("day TO day", "Day to day")]
    [InlineData(" ", "")]
    public void Given_AGroup_When_AnotherEnvelopeIsGrouped_Then_TheSameGroupIsUsedHoweverItIsTyped(string typed, string expected)
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeGrouped(Groceries, "Day to day"), Created(Fun)]);

        // When
        ledger.GroupEnvelope(Fun, typed);

        // Then
        ledger.NewEvents.Should().Equal(new EnvelopeGrouped(Fun, expected));
    }

    [Fact]
    public void Given_AnEnvelopeAloneInItsGroup_When_OnlyTheCapitalsChange_Then_TheGroupHasTheNewOnes()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeGrouped(Groceries, "home")]);

        // When
        ledger.GroupEnvelope(Groceries, "Home");

        // Then
        ledger.Envelopes.Should().Equal(new Envelope(Groceries, "Groceries", Group: "Home"));
    }

    [Fact]
    public void Given_ALongGroupName_When_AnEnvelopeIsGrouped_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        var group = () => ledger.GroupEnvelope(Groceries, new string('a', 101));

        // Then
        group.Should().Throw<RefusedException>().WithMessage("The name can't be longer than 100 characters.");
    }

    [Fact]
    public void Given_AnEnvelope_When_ANoteIsWritten_Then_ItIsKeptWithoutTheSpacesAroundIt()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        ledger.NoteEnvelope(Groceries, " Only the market ");

        // Then
        ledger.Envelopes.Single().Note.Should().Be("Only the market");
    }

    [Fact]
    public void Given_AnEnvelope_When_ItsNoteIsTooLong_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        var write = () => ledger.NoteEnvelope(Groceries, new string('a', 201));

        // Then
        write.Should().Throw<RefusedException>().WithMessage("The note can't be longer than 200 characters.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_ANoteIsWritten_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var write = () => ledger.NoteEnvelope(Groceries, "Old");

        // Then
        write.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_TwoEnvelopes_When_TheSecondIsPinned_Then_ItIsListedFirst()
    {
        // Given
        var ledger = Ledger.Replay([Created(Fun), Created(Groceries)]);

        // When
        ledger.PinEnvelope(Groceries, isPinned: true);

        // Then
        ledger.Envelopes.Should().Equal(new Envelope(Groceries, "Groceries", IsPinned: true), new Envelope(Fun, "Fun"));
    }

    [Fact]
    public void Given_APinnedEnvelope_When_ItIsUnpinned_Then_ItIsListedByNameAgain()
    {
        // Given
        var ledger = Ledger.Replay([Created(Fun), Created(Groceries), new EnvelopePinned(Groceries, true)]);

        // When
        ledger.PinEnvelope(Groceries, isPinned: false);

        // Then
        ledger.Envelopes.Should().Equal(new Envelope(Fun, "Fun"), new Envelope(Groceries, "Groceries"));
    }

    [Fact]
    public void Given_APinnedEnvelope_When_ItIsPinnedAgain_Then_NothingIsRecorded()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopePinned(Groceries, true)]);

        // When
        ledger.PinEnvelope(Groceries, isPinned: true);

        // Then
        ledger.NewEvents.Should().BeEmpty();
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_ItIsPinned_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var pin = () => ledger.PinEnvelope(Groceries, isPinned: true);

        // Then
        pin.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_ItIsGrouped_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var group = () => ledger.GroupEnvelope(Groceries, "Home");

        // Then
        group.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_ABlankName_When_EnvelopeIsCreated_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        var create = () => ledger.CreateEnvelope(Groceries, " ");

        // Then
        create.Should().Throw<RefusedException>().WithMessage("The name can't be blank.");
    }

    [Fact]
    public void Given_ANameWithALineBreak_When_EnvelopeIsCreated_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        var create = () => ledger.CreateEnvelope(Groceries, "Food\nand drink");

        // Then
        create.Should().Throw<RefusedException>().WithMessage("The name can't contain line breaks or control characters.");
    }

    [Fact]
    public void Given_ANameAlreadyInUse_When_AnotherEnvelopeTakesIt_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), Created(Fun)]);

        // When
        var rename = () => ledger.RenameEnvelope(Fun, "groceries");

        // Then
        rename.Should().Throw<RefusedException>().WithMessage("There is already one called groceries.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_Restored_Then_ItIsInUseAgainWithItsGoal()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeGoalSet(Groceries, Dollars(60m)), new EnvelopeArchived(Groceries)]);

        // When
        ledger.RestoreEnvelope(Groceries);

        // Then
        ledger.Envelopes.Should().Equal(new Envelope(Groceries, "Groceries", Goal: Dollars(60m)));
    }

    [Fact]
    public void Given_AnEnvelopeInUse_When_Restored_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        var restore = () => ledger.RestoreEnvelope(Groceries);

        // Then
        restore.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or isn't archived.");
    }

    [Fact]
    public void Given_AnUnknownEnvelope_When_Restored_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        var restore = () => ledger.RestoreEnvelope(Groceries);

        // Then
        restore.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or isn't archived.");
    }

    [Fact]
    public void Given_AnArchivedEnvelopeWhoseNameWasTaken_When_Restored_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeArchived(Groceries), new EnvelopeCreated(Fun, "groceries")]);

        // When
        var restore = () => ledger.RestoreEnvelope(Groceries);

        // Then
        restore.Should().Throw<RefusedException>().WithMessage("There is already one called Groceries.");
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_AnotherTakesItsName_Then_ItIsAccepted()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        ledger.CreateEnvelope(Fun, "Groceries");

        // Then
        ledger.NewEvents.Should().Equal(new EnvelopeCreated(Fun, "Groceries"));
    }

    [Fact]
    public void Given_AnEnvelope_When_Renamed_Then_TheNewNameIsListed()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries)]);

        // When
        ledger.RenameEnvelope(Groceries, "GROCERIES");

        // Then
        ledger.Envelopes.Should().Equal(new Envelope(Groceries, "GROCERIES"));
    }

    [Fact]
    public void Given_AnArchivedEnvelope_When_Renamed_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Created(Groceries), new EnvelopeArchived(Groceries)]);

        // When
        var rename = () => ledger.RenameEnvelope(Groceries, "Food");

        // Then
        rename.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }

    [Fact]
    public void Given_AnEmptyEnvelope_When_Archived_Then_ItIsMarkedArchived()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Created(Fun), Assigned(Fun, 5m, February)]);

        // When
        ledger.ArchiveEnvelope(Groceries, Today);

        // Then
        ledger.Envelopes.Should().Equal(new Envelope(Fun, "Fun"), new Envelope(Groceries, "Groceries", IsArchived: true));
    }

    [Fact]
    public void Given_AnEnvelopeWithMoneyInALaterMonth_When_Archived_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 5m, March)]);

        // When
        var archive = () => ledger.ArchiveEnvelope(Groceries, Today);

        // Then
        archive.Should().Throw<RefusedException>().WithMessage("Groceries can only be archived when it holds $0.");
    }

    [Fact]
    public void Given_AnEnvelopeThatIsOnlyEmptyFromNextMonth_When_Archived_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay(
        [
            Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 5m, February), new MoneyTakenBack(Groceries, March, Dollars(5m)),
        ]);

        // When
        var archive = () => ledger.ArchiveEnvelope(Groceries, Today);

        // Then
        archive.Should().Throw<RefusedException>().WithMessage("Groceries can only be archived when it holds $0.");
    }

    [Fact]
    public void Given_AnOverspentEnvelope_When_Archived_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([Opened(Everyday, 100m), Created(Groceries), Spent(Groceries, 5m, February)]);

        // When
        var archive = () => ledger.ArchiveEnvelope(Groceries, Today);

        // Then
        archive.Should().Throw<RefusedException>().WithMessage("Groceries can only be archived when it holds $0.");
    }

    [Fact]
    public void Given_AnEnvelopeEmptiedThisMonth_When_Archived_Then_LastMonthsLeftoverDoesNotMatter()
    {
        // Given
        var ledger = Ledger.Replay(
        [
            Opened(Everyday, 100m), Created(Groceries), Assigned(Groceries, 5m, January), new MoneyTakenBack(Groceries, February, Dollars(5m)),
        ]);

        // When
        ledger.ArchiveEnvelope(Groceries, Today);

        // Then
        ledger.NewEvents.Should().Equal(new EnvelopeArchived(Groceries));
    }

    [Fact]
    public void Given_AnUnknownEnvelope_When_Archived_Then_ItIsRefused()
    {
        // Given
        var ledger = Ledger.Replay([]);

        // When
        var archive = () => ledger.ArchiveEnvelope(Groceries, Today);

        // Then
        archive.Should().Throw<RefusedException>().WithMessage("That envelope doesn't exist or is archived.");
    }
}
