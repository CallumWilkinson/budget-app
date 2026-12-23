namespace BudgetLedger.Domain;

/// <summary>
/// A request broke a budget rule, so nothing changed. The message tells the household why.
/// </summary>
/// <param name="reason">Plain English, shown to the household.</param>
public sealed class RefusedException(string reason) : Exception(reason);
