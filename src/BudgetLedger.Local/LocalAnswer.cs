namespace BudgetLedger.Local;

/// <summary>
/// What a server would have answered.
/// </summary>
/// <param name="Status">The HTTP status code.</param>
/// <param name="Type">What the body is, such as application/json.</param>
/// <param name="Body">The answer.</param>
/// <param name="Saved">What happened to the budget, one saved event a line. Whoever asked has to keep these.</param>
public sealed record LocalAnswer(int Status, string Type, string Body, IReadOnlyList<string> Saved);
