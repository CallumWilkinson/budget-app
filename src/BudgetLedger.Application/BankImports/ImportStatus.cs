namespace BudgetLedger.Application.BankImports;

public enum ImportStatus
{
    New = 0,

    /// <summary>The account already has an entry for this amount on this date.</summary>
    AlreadyThere = 1,

    /// <summary>The account's opening balance already includes it.</summary>
    BeforeOpening = 2,

    /// <summary>The balance was corrected on or after that date, so the correction may already include it.</summary>
    BeforeCorrection = 3,
}
