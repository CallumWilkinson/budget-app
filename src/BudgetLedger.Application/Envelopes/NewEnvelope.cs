namespace BudgetLedger.Application.Envelopes;

/// <summary>
/// An envelope to create.
/// </summary>
/// <param name="Name">What the household calls it.</param>
/// <param name="Group">What it is shown under.</param>
public sealed record NewEnvelope(string Name, string Group);
