namespace BudgetLedger.Local;

/// <summary>
/// The app on one device has one budget. It keeps the same ID everywhere, so that a backup works on another device.
/// </summary>
internal static class Household
{
    public static readonly Guid Id = new("b0d9e700-0000-7000-8000-000000000001");
}
