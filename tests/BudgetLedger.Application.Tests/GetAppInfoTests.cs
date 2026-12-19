using BudgetLedger.Application.About;

namespace BudgetLedger.Application.Tests;

public sealed class GetAppInfoTests
{
    [Fact]
    public void Given_RunningApplication_When_AppInfoRequested_Then_DescribesBudgetLedgerInAud()
    {
        // Given
        var expected = new AppInfo(Name: "budget-ledger", Currency: "AUD");

        // When
        var actual = GetAppInfo.Execute();

        // Then
        actual.Should().Be(expected);
    }
}
