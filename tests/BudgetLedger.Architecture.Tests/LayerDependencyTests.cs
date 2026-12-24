using System.Reflection;
using BudgetLedger.Application.About;
using BudgetLedger.Domain;
using BudgetLedger.Infrastructure;
using BudgetLedger.Local;
using NetArchTest.Rules;

namespace BudgetLedger.Architecture.Tests;

/// <summary>
/// Dependencies point inwards only: Api -> Infrastructure -> Application -> Domain, and Local -> Application -> Domain.
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly Domain = typeof(Money).Assembly;
    private static readonly Assembly Application = typeof(GetAppInfo).Assembly;
    private static readonly Assembly Infrastructure = typeof(DependencyInjection).Assembly;
    private static readonly Assembly Local = typeof(LocalApp).Assembly;

    [Fact]
    public void Given_DomainLayer_When_DependenciesInspected_Then_DependsOnNoOtherLayerOrFramework()
    {
        // Given
        var domainTypes = Types.InAssembly(Domain);

        // When
        var result = domainTypes.ShouldNot()
            .HaveDependencyOnAny(
                "BudgetLedger.Application",
                "BudgetLedger.Infrastructure",
                "BudgetLedger.Local",
                "BudgetLedger.Api",
                "Microsoft.AspNetCore",
                "Microsoft.Extensions",
                "Npgsql",
                "Marten")
            .GetResult();

        // Then
        result.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Fact]
    public void Given_ApplicationLayer_When_DependenciesInspected_Then_DependsOnNeitherInfrastructureNorApi()
    {
        // Given
        var applicationTypes = Types.InAssembly(Application);

        // When
        var result = applicationTypes.ShouldNot()
            .HaveDependencyOnAny(
                "BudgetLedger.Infrastructure",
                "BudgetLedger.Local",
                "BudgetLedger.Api",
                "Microsoft.AspNetCore",
                "Npgsql",
                "Marten")
            .GetResult();

        // Then
        result.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Fact]
    public void Given_InfrastructureLayer_When_DependenciesInspected_Then_DoesNotDependOnApi()
    {
        // Given
        var infrastructureTypes = Types.InAssembly(Infrastructure);

        // When
        var result = infrastructureTypes.ShouldNot()
            .HaveDependencyOn("BudgetLedger.Api")
            .GetResult();

        // Then
        result.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Fact]
    public void Given_TheAppWithoutAServer_When_DependenciesInspected_Then_NothingInItCanUseTheServerOrTheNetwork()
    {
        // Given
        var localTypes = Types.InAssemblies([Domain, Application, Local]);

        // When
        var result = localTypes.ShouldNot()
            .HaveDependencyOnAny(
                "BudgetLedger.Infrastructure",
                "BudgetLedger.Api",
                "Microsoft.AspNetCore",
                "Npgsql",
                "Marten",
                "System.Net")
            .GetResult();

        // Then
        result.FailingTypeNames.Should().BeNullOrEmpty();
    }
}
