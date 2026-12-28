namespace BudgetLedger.Local;

/// <summary>
/// Answers some of the addresses that the API also answers.
/// </summary>
internal interface IRoutes
{
    /// <summary>
    /// Does what was asked.
    /// </summary>
    /// <param name="request">What was asked.</param>
    /// <exception cref="UnknownAddressException">These routes don't know the address.</exception>
    Task<Reply> Answer(LocalRequest request);
}
