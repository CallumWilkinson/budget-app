namespace BudgetLedger.Local.Tests;

/// <summary>
/// Budgets are saved in people's browsers and backups, where nobody can change them later. If a test here fails, a
/// change to an event would make them unreadable. Fix the event, never the lines below: they were written by the first
/// version of this app.
/// </summary>
public sealed class SavedFormatTests : LocalTestBase
{
    private static readonly string[] Lines =
    [
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"AccountClosed","event":{"accountId":"01a2a592-0722-71a4-af0d-3349b2843877"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"AccountOpened","event":{"accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","name":"Everyday","openingBalance":500000,"openedOn":"2026-01-01"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"AccountRenamed","event":{"accountId":"01a2a592-05d4-7b43-9802-599342a6da0c","name":"Rainy day"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"AccountReopened","event":{"accountId":"01a2a592-0722-71a4-af0d-3349b2843877"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BalanceCorrected","event":{"entryId":"01a2a592-05f7-754f-99b3-67af15f8ab42","accountId":"01a2a592-05d4-7b43-9802-599342a6da0c","change":5000,"date":"2026-12-24"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillAdded","event":{"billId":"01a2a592-06ac-73af-a85b-8d4bc17943c1","name":"Rent","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","envelopeId":"01a2a592-05e1-719e-8d3b-f9a6e3a76f2f","amount":40000,"firstDue":"2026-12-24","every":"Weekly","toAccountId":"01a2a592-05d4-7b43-9802-599342a6da0c"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillAdded","event":{"billId":"01a2a592-06ac-73af-a85b-8d4bc17943c1","name":"Rent","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","envelopeId":"01a2a592-05e1-719e-8d3b-f9a6e3a76f2f","amount":40000,"firstDue":"2026-12-24","every":"Fortnightly","toAccountId":null}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillAdded","event":{"billId":"01a2a592-06ac-73af-a85b-8d4bc17943c1","name":"Rent","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","envelopeId":"01a2a592-05e1-719e-8d3b-f9a6e3a76f2f","amount":40000,"firstDue":"2026-12-24","every":"Monthly","toAccountId":null}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillAdded","event":{"billId":"01a2a592-06ac-73af-a85b-8d4bc17943c1","name":"Rent","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","envelopeId":"01a2a592-05e1-719e-8d3b-f9a6e3a76f2f","amount":40000,"firstDue":"2026-12-24","every":"Quarterly","toAccountId":null}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillAdded","event":{"billId":"01a2a592-06ac-73af-a85b-8d4bc17943c1","name":"Rent","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","envelopeId":"01a2a592-05e1-719e-8d3b-f9a6e3a76f2f","amount":40000,"firstDue":"2026-12-24","every":"Yearly","toAccountId":null}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillChanged","event":{"billId":"01a2a592-06ac-73af-a85b-8d4bc17943c1","name":"Rent","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","envelopeId":null,"amount":41000,"firstDue":"2026-12-24","every":"Weekly","toAccountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillPaid","event":{"billId":"01a2a592-06ac-73af-a85b-8d4bc17943c1","entryId":"01a2a592-06c3-7823-9173-6c1e9369fd68","amount":41000}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillSkipped","event":{"billId":"01a2a592-06ac-73af-a85b-8d4bc17943c1"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BillStopped","event":{"billId":"01a2a592-06cb-7dab-87f6-dde7dcf92d60"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"BudgetCleared","event":{}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EntryUndone","event":{"entryId":"01a2a592-0673-7374-8a50-04ba9c3835c3"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EnvelopeArchived","event":{"envelopeId":"01a2a592-0722-7ba6-960e-7a8a9b6736da"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EnvelopeCreated","event":{"envelopeId":"01a2a592-05da-773b-b6f1-ef4b22dc6c2c","name":"Groceries"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EnvelopeGoalSet","event":{"envelopeId":"01a2a592-05da-773b-b6f1-ef4b22dc6c2c","goal":30000,"goalBy":"2027-06-01"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EnvelopeGrouped","event":{"envelopeId":"01a2a592-05ea-79d9-8eb0-fb34d11bdf54","group":"Extras"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EnvelopeNoted","event":{"envelopeId":"01a2a592-05da-773b-b6f1-ef4b22dc6c2c","note":"Not takeaway"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EnvelopePinned","event":{"envelopeId":"01a2a592-05da-773b-b6f1-ef4b22dc6c2c","isPinned":true}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EnvelopeRenamed","event":{"envelopeId":"01a2a592-05da-773b-b6f1-ef4b22dc6c2c","name":"Food"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"EnvelopeRestored","event":{"envelopeId":"01a2a592-0722-7ba6-960e-7a8a9b6736da"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"ExampleStarted","event":{}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"IncomeRecorded","event":{"entryId":"01a2a592-0664-7dae-823a-b63e3a878b0a","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","amount":200000,"date":"2026-01-15","description":"Pay"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"MoneyAssigned","event":{"envelopeId":"01a2a592-05e1-719e-8d3b-f9a6e3a76f2f","month":"2026-01-01","amount":90000}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"MoneyMoved","event":{"fromEnvelopeId":"01a2a592-05e1-719e-8d3b-f9a6e3a76f2f","toEnvelopeId":"01a2a592-05da-773b-b6f1-ef4b22dc6c2c","month":"2026-12-01","amount":500}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"MoneyTakenBack","event":{"envelopeId":"01a2a592-05e1-719e-8d3b-f9a6e3a76f2f","month":"2026-12-01","amount":1000}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"RefundRecorded","event":{"entryId":"01a2a592-0694-7106-aa63-8d054614fc88","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","envelopeId":"01a2a592-05da-773b-b6f1-ef4b22dc6c2c","amount":500,"date":"2026-01-19","description":"Returned"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"SpendingRecorded","event":{"entryId":"01a2a592-068e-7ef2-8db6-0b122561b04c","accountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","envelopeId":"01a2a592-05da-773b-b6f1-ef4b22dc6c2c","amount":1000,"date":"2026-01-18","description":"Big shop","splitId":"01a2a592-068e-7a89-90dc-17cc92ba0e28"}}""",
        """{"savedAt":"2026-12-24T01:02:20.455392+00:00","type":"TransferRecorded","event":{"entryId":"01a2a592-069a-70a4-bc63-7f05375ee755","fromAccountId":"01a2a592-05a9-7201-9d87-2f7a27636ae7","toAccountId":"01a2a592-05d4-7b43-9802-599342a6da0c","amount":2500,"date":"2026-01-20","description":"Save"}}""",
    ];

    public static TheoryData<string> SavedByTheFirstVersion { get; } = new(Lines);

    [Theory]
    [MemberData(nameof(SavedByTheFirstVersion))]
    public void Given_ALineThatTheFirstVersionSaved_When_ItIsRead_Then_NothingInItIsLost(string line)
    {
        // Given
        var saved = line;

        // When
        var lost = ListWhatIsLost(saved);

        // Then
        lost.Should().BeEmpty();
    }

    [Fact]
    public void Given_TheLinesAbove_When_TheirKindsAreListed_Then_EveryKindOfEventIsThere()
    {
        // Given
        var lines = Lines;

        // When
        var kinds = lines.Select(KindOf).Distinct(StringComparer.Ordinal);

        // Then
        kinds.Should().BeEquivalentTo(SavedEventJson.Types.Keys);
    }
}
