namespace BudgetLedger.Application.Addresses;

/// <summary>
/// A file that the app makes.
/// </summary>
/// <param name="Type">What it is, such as text/csv.</param>
/// <param name="Name">What to save it as, or null to show it instead.</param>
/// <param name="Text">What is in it.</param>
public sealed record TextFile(string Type, string? Name, string Text);
