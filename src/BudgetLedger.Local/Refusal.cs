namespace BudgetLedger.Local;

/// <summary>
/// Why something wasn't done, in the same form as the API's.
/// </summary>
/// <param name="Detail">The reason, in plain English.</param>
internal sealed record Refusal(string Detail);
