using CsCheck;

namespace BudgetLedger.Domain.Tests;

public sealed class MoneyTests
{
    [Fact]
    public void Given_WholeCentDollarAmount_When_CreatedFromDollars_Then_StoresCents()
    {
        // Given
        const decimal dollars = 12.34m;

        // When
        var money = Money.FromDollars(dollars);

        // Then
        money.Should().Be(new Money(1234));
    }

    [Fact]
    public void Given_FractionOfACent_When_CreatedFromDollars_Then_Throws()
    {
        // Given
        const decimal dollars = 0.005m;

        // When
        var create = () => Money.FromDollars(dollars);

        // Then
        create.Should().Throw<ArgumentException>()
            .WithMessage("Amounts must be a whole number of cents.*")
            .WithParameterName("dollars");
    }

    [Fact]
    public void Given_DollarAmountBeyondRange_When_CreatedFromDollars_Then_Throws()
    {
        // Given
        const decimal dollars = decimal.MaxValue / 100m;

        // When
        var create = () => Money.FromDollars(decimal.Truncate(dollars));

        // Then
        create.Should().Throw<OverflowException>();
    }

    [Fact]
    public void Given_TwoAmounts_When_Added_Then_ReturnsTheirSum()
    {
        // Given
        var left = new Money(1050);
        var right = new Money(250);

        // When
        var sum = left + right;

        // Then
        sum.Should().Be(new Money(1300));
    }

    [Fact]
    public void Given_TwoAmounts_When_Subtracted_Then_ReturnsTheirDifference()
    {
        // Given
        var left = new Money(1050);
        var right = new Money(250);

        // When
        var difference = left - right;

        // Then
        difference.Should().Be(new Money(800));
    }

    [Fact]
    public void Given_ManyRandomAmounts_When_AddedAndTakenAway_Then_TheOriginalAmountRemains()
    {
        // Given
        var money = Gen.Int.Select(cents => new Money(cents));
        var amounts = money.Select(money);

        // When
        var addThenTakeAway = () => amounts.Sample((original, change) => original + change - change == original, iter: 10_000);

        // Then
        addThenTakeAway.Should().NotThrow();
    }

    [Fact]
    public void Given_LargestAmount_When_OneCentAdded_Then_Throws()
    {
        // Given
        var largest = new Money(long.MaxValue);

        // When
        var add = () => largest + new Money(1);

        // Then
        add.Should().Throw<OverflowException>();
    }

    [Fact]
    public void Given_SmallestAmount_When_OneCentSubtracted_Then_Throws()
    {
        // Given
        var smallest = new Money(long.MinValue);

        // When
        var subtract = () => smallest - new Money(1);

        // Then
        subtract.Should().Throw<OverflowException>();
    }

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
