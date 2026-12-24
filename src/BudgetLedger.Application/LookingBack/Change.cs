namespace BudgetLedger.Application.LookingBack;

/// <summary>
/// One thing that somebody in the household did.
/// </summary>
/// <param name="Number">Its place in the history, starting from 1.</param>
/// <param name="SavedAt">When it was done.</param>
/// <param name="Text">What was done, in plain English.</param>
/// <param name="By">The email address of whoever did it, when that is known.</param>
public sealed record Change(int Number, DateTimeOffset SavedAt, string Text, string? By);
