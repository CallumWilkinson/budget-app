using BudgetLedger.Api;
using BudgetLedger.Api.Endpoints;
using BudgetLedger.Application.About;
using BudgetLedger.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Budget")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Budget' is missing.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddApi();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // In development, malformed requests arrive here as exceptions; they are still the sender's mistake.
    StatusCodeSelector = exception => exception is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();

var api = app.MapGroup("/api");
api.MapGet("/info", GetAppInfo.Execute).AllowAnonymous();
api.MapAuthEndpoints();
api.MapAccountEndpoints();
api.MapEnvelopeEndpoints();
api.MapEntryEndpoints();
api.MapBudgetEndpoints();
api.MapImportEndpoints();
api.MapReportEndpoints();

await app.RunAsync();
