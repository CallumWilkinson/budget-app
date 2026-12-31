using Mono.Cecil;

namespace BudgetLedger.Architecture.Tests;

/// <summary>
/// The Windows app is only a window around the browser edition's pages, and it handles the whole budget file.
/// </summary>
public sealed class WindowsAppTests
{
    [Fact]
    public void Given_TheWindowsApp_When_CompiledCodeInspected_Then_ItUsesNeitherTheNetworkNorTheOtherLayers()
    {
        // Given
        using var app = ModuleDefinition.ReadModule(FindCompiledApp());

        // When
        var usedTypes = app.GetTypeReferences().Select(type => type.FullName);

        // Then
        usedTypes.Should().NotContain(type =>
            type.StartsWith("System.Net", StringComparison.Ordinal) || type.StartsWith("BudgetLedger.", StringComparison.Ordinal));
    }

    /// <summary>These tests can't refer to a program that only runs on Windows, so this finds the one that was built with them. Build the whole solution first, as scripts/check.sh does.</summary>
    private static string FindCompiledApp()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory);
        var configuration = output.Parent!.Name;

        return Path.Combine(output.FullName, "../../../../../src/BudgetLedger.Windows/bin", configuration, "net10.0-windows/BudgetLedger.Windows.dll");
    }
}
