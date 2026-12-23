using BudgetLedger.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace BudgetLedger.Api;

/// <summary>
/// Answers a broken budget rule with 422 and the reason in plain English.
/// </summary>
/// <param name="problems">Writes the standard problem details format.</param>
internal sealed class RefusalHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RefusedException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;

        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Title = "Refused", Detail = exception.Message, Status = StatusCodes.Status422UnprocessableEntity },
        });
    }
}
