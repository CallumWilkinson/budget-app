using BudgetLedger.Domain;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// A line of a bank's file, before the household decides what to do with it.
/// </summary>
/// <param name="Id">Sent back when it is imported, so that it can only be imported once.</param>
/// <param name="Date">When the money moved.</param>
/// <param name="Amount">Positive for money in, negative for money out.</param>
/// <param name="Description">What the bank wrote about it.</param>
/// <param name="Status">Whether it is worth importing.</param>
/// <param name="EnvelopeId">For money out, the envelope last used for the same description.</param>
/// <param name="SimilarOn">For a new line, the date of an entry for the same amount a few days apart, which may be the same thing.</param>
/// <param name="BillId">For any other new line, the bill or regular income for the same amount that is due then.</param>
public sealed record ImportPreviewRow(Guid Id, DateOnly Date, Money Amount, string Description, ImportStatus Status, Guid? EnvelopeId, DateOnly? SimilarOn, Guid? BillId);
