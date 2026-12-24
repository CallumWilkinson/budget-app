namespace BudgetLedger.Application.BankImports;

/// <summary>
/// What became of a bank's file.
/// </summary>
/// <param name="Added">How many lines are new.</param>
/// <param name="AlreadyThere">How many lines the account already had.</param>
/// <param name="TooEarly">How many lines are from before the account was opened or corrected, so its balance may already include them.</param>
/// <param name="LastDay">The date of the newest line.</param>
public sealed record SortedFile(int Added, int AlreadyThere, int TooEarly, DateOnly LastDay);
