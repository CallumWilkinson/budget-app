namespace BudgetLedger.Domain.Tests;

public sealed class MoneyTests
{
    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void Given_AmountInCents_When_CheckedForNegative_Then_ReportsWhetherBelowZero(long cents, bool expected)
    {
        // Given
        var money = new Money(cents);

        // When
        var isNegative = money.IsNegative;

        // Then
        isNegative.Should().Be(expected);
    }

    [Fact]
    public void Given_ZeroConstant_When_Read_Then_HoldsNoCents()
    {
        // Given
        var zero = Money.Zero;

        // When
        var cents = zero.Cents;

        // Then
        cents.Should().Be(0);
    }
}
