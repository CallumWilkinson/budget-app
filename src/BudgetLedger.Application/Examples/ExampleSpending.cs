using BudgetLedger.Domain;

namespace BudgetLedger.Application.Examples;

/// <summary>
/// Something the example household pays for every month.
/// </summary>
/// <param name="Day">The day of the month.</param>
/// <param name="Envelope">The name of the envelope it comes out of.</param>
/// <param name="Amount">How much, in the first month.</param>
/// <param name="Rise">How much more it costs each month after that.</param>
/// <param name="Description">What it was.</param>
internal sealed record ExampleSpending(int Day, string Envelope, Money Amount, Money Rise, string Description);
