using BudgetLedger.Domain.Events;
using CsCheck;

namespace BudgetLedger.Domain.Tests;

/// <summary>
/// Thousands of random sequences of actions, each checked after every step.
/// </summary>
public sealed class SafetyRuleTests : LedgerTestBase
{
    private const int _sequences = 1_000;

    private static readonly DateOnly[] MonthEnds = [new(2025, 12, 31), new(2026, 1, 31), new(2026, 2, 28), new(2026, 3, 31), new(2026, 4, 30)];
    private static readonly Guid[] Accounts = [Everyday, Savings];
    private static readonly Guid[] Envelopes = [Groceries, Fun];
    private static readonly LedgerEvent[] Start = [Opened(Everyday, 500m), Opened(Savings, 0m), Created(Groceries), Created(Fun), Bill(OpeningDay, BillFrequency.Weekly)];

    private static readonly Gen<RandomAction[]> Sequence = Gen.Enum<ActionKind>()
        .Select(Gen.Int[0, 1], Gen.Int[0, 1], Gen.Long[1, 40_000], Gen.Int[0, 80], Gen.Int[0, 30])
        .Select((kind, account, envelope, cents, day, entry) => new RandomAction(kind, account, envelope, new Money(cents), day, entry))
        .Array[1, 30];

    private enum ActionKind
    {
        Income = 0,
        Spending = 1,
        Refund = 2,
        Transfer = 3,
        Undo = 4,
        Assign = 5,
        TakeBack = 6,
        Move = 7,
        Correct = 8,
        SameAsLastMonth = 9,
        SetGoal = 10,
        AssignToGoals = 11,
        PayBill = 12,
        CloseAccount = 13,
        ReopenAccount = 14,
        ArchiveEnvelope = 15,
        RestoreEnvelope = 16,
        CoverOverspending = 17,
        StartFrom = 18,
    }

    [Fact]
    public void Given_RandomActions_When_EachIsTaken_Then_NoCentAppearsOrVanishes()
    {
        // Given
        var sequences = Sequence;

        // When
        var check = () => sequences.Sample(actions => HoldsAfterEach(actions, MatchesSimpleCalculator), iter: _sequences);

        // Then
        check.Should().NotThrow();
    }

    [Fact]
    public void Given_RandomActions_When_EachIsTaken_Then_MoneyInAccountsIsMoneyInEnvelopesPlusUnassigned()
    {
        // Given
        var sequences = Sequence;

        // When
        var check = () => sequences.Sample(actions => HoldsAfterEach(actions, AccountsMatchEnvelopesPlusUnassigned), iter: _sequences);

        // Then
        check.Should().NotThrow();
    }

    [Fact]
    public void Given_RandomActions_When_MoneyIsAssigned_Then_NoMonthEverUsesMoneyItDoesNotHave()
    {
        // Given
        var sequences = Sequence;

        // When
        var check = () => sequences.Sample(actions => HoldsAfterEach(actions, AssigningLeavesNoLaterMonthShort), iter: _sequences);

        // Then
        check.Should().NotThrow();
    }

    [Fact]
    public void Given_RandomActions_When_TheirHistoryIsReplayed_Then_EveryBalanceIsTheSame()
    {
        // Given
        var sequences = Sequence;

        // When
        var check = () => sequences.Sample(actions => HoldsAfterEach(actions, ReplayGivesTheSameBalances), iter: _sequences);

        // Then
        check.Should().NotThrow();
    }

    [Fact]
    public void Given_RandomActions_When_AccountsCloseAndEnvelopesAreArchived_Then_TheyHoldNothingUntilTheyAreBroughtBack()
    {
        // Given
        var sequences = Sequence;

        // When
        var check = () => sequences.Sample(actions => HoldsAfterEach(actions, WhatIsPutAwayHoldsNothing), iter: _sequences);

        // Then
        check.Should().NotThrow();
    }

    private static bool HoldsAfterEach(RandomAction[] actions, Func<Ledger, bool> rule)
    {
        var ledger = Ledger.Replay(Start);

        for (var i = 0; i < actions.Length; i++)
        {
            var (action, entryId) = (actions[i], EntryId(i));
            AttemptRefusedAction(() => Take(action, ledger, entryId));

            if (!rule(ledger))
            {
                return false;
            }
        }

        return true;
    }

    private static void Take(RandomAction action, Ledger ledger, Guid entryId)
    {
        var (account, otherAccount) = (Accounts[action.Account], Accounts[1 - action.Account]);
        var (envelope, otherEnvelope) = (Envelopes[action.Envelope], Envelopes[1 - action.Envelope]);
        var date = OpeningDay.AddDays(action.Day);

        switch (action.Kind)
        {
            case ActionKind.Income:
                ledger.RecordIncome(entryId, account, action.Amount, date, "", Today);
                break;
            case ActionKind.Spending:
                ledger.RecordSpending(entryId, account, envelope, action.Amount, date, "", Today);
                break;
            case ActionKind.Refund:
                ledger.RecordRefund(entryId, account, envelope, action.Amount, date, "", Today);
                break;
            case ActionKind.Transfer:
                ledger.RecordTransfer(entryId, account, otherAccount, action.Amount, date, "", Today);
                break;
            case ActionKind.Undo:
                ledger.UndoEntry(EntryId(action.Entry));
                break;
            case ActionKind.Assign:
                ledger.Assign(envelope, date, action.Amount, Today);
                break;
            case ActionKind.TakeBack:
                ledger.TakeBack(envelope, date, action.Amount, Today);
                break;
            case ActionKind.Move:
                ledger.Move(envelope, otherEnvelope, date, action.Amount, Today);
                break;
            case ActionKind.Correct:
                ledger.CorrectBalance(entryId, account, action.Amount, Today);
                break;
            case ActionKind.SameAsLastMonth:
                ledger.AssignSameAsLastMonth(date, Today);
                break;
            case ActionKind.SetGoal:
                ledger.SetGoal(envelope, action.Amount, null, Today);
                break;
            case ActionKind.AssignToGoals:
                ledger.AssignToGoals(date, Today);
                break;
            case ActionKind.PayBill:
                ledger.PayBill(entryId, RentBill, ledger.Bills.Single().Due, action.Amount, date, Today);
                break;
            case ActionKind.StartFrom:
                ledger.StartFrom(entryId, account, action.Amount, ledger.EntryDays(account).DefaultIfEmpty().Max(), Today);
                break;
            case ActionKind.CoverOverspending:
                ledger.CoverOverspending(date, Today);
                break;
            default:
                PutAwayOrBringBack(action.Kind, ledger, account, envelope);
                break;
        }
    }

    private static void PutAwayOrBringBack(ActionKind kind, Ledger ledger, Guid account, Guid envelope)
    {
        switch (kind)
        {
            case ActionKind.CloseAccount:
                ledger.CloseAccount(account);
                break;
            case ActionKind.ReopenAccount:
                ledger.ReopenAccount(account);
                break;
            case ActionKind.ArchiveEnvelope:
                ledger.ArchiveEnvelope(envelope, Today);
                break;
            case ActionKind.RestoreEnvelope:
                ledger.RestoreEnvelope(envelope);
                break;
            default:
                throw new InvalidOperationException($"No action for {kind}.");
        }
    }

    private static bool WhatIsPutAwayHoldsNothing(Ledger ledger) =>
        ledger.Accounts.Where(account => account.IsClosed).All(account => ledger.AccountBalance(account.Id) == Money.Zero)
        && ledger.Envelopes.Where(envelope => envelope.IsArchived).All(envelope => ledger.EnvelopeBalance(envelope.Id, MonthEnds[^1]) == Money.Zero);

    private static bool MatchesSimpleCalculator(Ledger ledger)
    {
        var calculator = new SimpleCalculator([.. Start, .. ledger.NewEvents]);

        return Accounts.All(account => ledger.AccountBalance(account).Cents == calculator.AccountCents(account))
            && MonthEnds.All(month => ledger.Unassigned(month).Cents == calculator.UnassignedCents(month)
                && Envelopes.All(envelope => ledger.EnvelopeBalance(envelope, month).Cents == calculator.EnvelopeCents(envelope, month)));
    }

    private static bool AccountsMatchEnvelopesPlusUnassigned(Ledger ledger) =>
        // Every date is before the last month's end, so account balances are as at that month.
        Accounts.Sum(account => ledger.AccountBalance(account).Cents)
        == Envelopes.Sum(envelope => ledger.EnvelopeBalance(envelope, MonthEnds[^1]).Cents) + ledger.Unassigned(MonthEnds[^1]).Cents;

    private static bool AssigningLeavesNoLaterMonthShort(Ledger ledger) =>
        (ledger.NewEvents.Count == 0 ? null : ledger.NewEvents[^1]) is not MoneyAssigned assigned
        || MonthEnds.Where(month => month > assigned.Month).All(month => !ledger.Unassigned(month).IsNegative);

    private static bool ReplayGivesTheSameBalances(Ledger ledger)
    {
        var replayed = Ledger.Replay([.. Start, .. ledger.NewEvents]);

        return Balances(replayed).SequenceEqual(Balances(ledger));
    }

    private static IEnumerable<Money> Balances(Ledger ledger) =>
        Accounts.Select(ledger.AccountBalance)
            .Concat(MonthEnds.Select(ledger.Unassigned))
            .Concat(MonthEnds.SelectMany(month => Envelopes.Select(envelope => ledger.EnvelopeBalance(envelope, month))));

    private static Guid EntryId(int number) => new(number, 0, 0, [0, 0, 0, 0, 0, 0, 0, 1]);

    private sealed record RandomAction(ActionKind Kind, int Account, int Envelope, Money Amount, int Day, int Entry);
}
