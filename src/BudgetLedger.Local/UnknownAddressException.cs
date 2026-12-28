namespace BudgetLedger.Local;

/// <summary>
/// The app's pages asked for something that doesn't exist.
/// </summary>
internal sealed class UnknownAddressException() : Exception("There is nothing at that address.");
