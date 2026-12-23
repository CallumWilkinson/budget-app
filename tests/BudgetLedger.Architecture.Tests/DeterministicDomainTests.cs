using BudgetLedger.Domain;

namespace BudgetLedger.Architecture.Tests;

/// <summary>
/// Replaying the same events must always give the same balances, so the Domain gets times and new IDs as inputs
/// and counts money in whole cents.
/// </summary>
public sealed class DeterministicDomainTests
{
    [Fact]
    public void Given_DomainLayer_When_CompiledCodeInspected_Then_UsesNoClockRandomnessFilesOrFloatingPoint()
    {
        // Given
        var domain = typeof(Money).Assembly;

        // When
        var forbiddenUses = string.Join(Environment.NewLine, ForbiddenUse.FindIn(domain));

        // Then
        forbiddenUses.Should().BeEmpty("the Application layer passes in times and new IDs, and money is whole cents");
    }

    [Fact]
    public void Given_SampleOfEachForbiddenUse_When_CompiledCodeInspected_Then_ReportsEverySampleExceptTheAllowedOnes()
    {
        // Given
        var samples = typeof(ForbiddenUseSamples);

        // When
        var reportedMembers = ForbiddenUse.FindIn(samples.Assembly)
            .Where(use => use.Type.StartsWith(samples.FullName!, StringComparison.Ordinal))
            .Select(use => use.Member)
            .Distinct(StringComparer.Ordinal);

        // Then
        reportedMembers.Should().BeEquivalentTo(
            nameof(ForbiddenUseSamples.DateTimeNow),
            nameof(ForbiddenUseSamples.DateTimeUtcNow),
            nameof(ForbiddenUseSamples.DateTimeToday),
            nameof(ForbiddenUseSamples.DateTimeOffsetNow),
            nameof(ForbiddenUseSamples.DateTimeOffsetUtcNow),
            nameof(ForbiddenUseSamples.InjectedClock),
            nameof(ForbiddenUseSamples.ElapsedTime),
            nameof(ForbiddenUseSamples.TickCount),
            nameof(ForbiddenUseSamples.MachineTimeZone),
            nameof(ForbiddenUseSamples.MachineLocalTime),
            nameof(ForbiddenUseSamples.MachineLocalDateTime),
            nameof(ForbiddenUseSamples.AssumedLocalDateTime),
            nameof(ForbiddenUseSamples.AssumedLocalOffset),
            nameof(ForbiddenUseSamples.AssumedLocalText),
            nameof(ForbiddenUseSamples.AssumedLocalTextTried),
            nameof(ForbiddenUseSamples.AssumedLocalConversion),
            nameof(ForbiddenUseSamples.RandomNumber),
            nameof(ForbiddenUseSamples.SecureRandomNumber),
            nameof(ForbiddenUseSamples.RandomId),
            nameof(ForbiddenUseSamples.RandomTimeOrderedId),
            nameof(ForbiddenUseSamples.RandomOrder),
            nameof(ForbiddenUseSamples.RandomTextHash),
            nameof(ForbiddenUseSamples.RandomTextHashFromComparer),
            nameof(ForbiddenUseSamples.RandomObjectHash),
            nameof(ForbiddenUseSamples.RandomCombinedHash),
            nameof(ForbiddenUseSamples.RandomImmutableDictionaryOrder),
            nameof(ForbiddenUseSamples.RandomImmutableSetOrder),
            nameof(ForbiddenUseSamples.RandomFrozenSetOrder),
            nameof(ForbiddenUseSamples.RandomConcurrentDictionaryOrder),
            nameof(ForbiddenUseSamples.FileRead),
            nameof(ForbiddenUseSamples.DoubleConstant),
            nameof(ForbiddenUseSamples.DoubleReturned),
            nameof(ForbiddenUseSamples.FloatAccepted),
            nameof(ForbiddenUseSamples.HalfAccepted),
            nameof(ForbiddenUseSamples.DoubleLiteral),
            nameof(ForbiddenUseSamples.DoubleDivision),
            nameof(ForbiddenUseSamples.DoubleFromLibrary),
            nameof(ForbiddenUseSamples.DoubleInsideGeneric));
    }
}
