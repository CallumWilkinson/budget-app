using BudgetLedger.Api;
using BudgetLedger.Api.Endpoints;
using BudgetLedger.Application.About;
using BudgetLedger.Application.Addresses;
using BudgetLedger.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Budget")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Budget' is missing.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddApi();
builder.Services.AddSignInLimit(builder.Configuration);

var app = builder.Build();

app.UseHsts();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // In development, malformed requests arrive here as exceptions; they are still the sender's mistake.
    StatusCodeSelector = exception => exception is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();
app.UseWebPages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health").AllowAnonymous();

var api = app.MapGroup("/api");
api.MapGet("/info", GetAppInfo.Execute).AllowAnonymous();
api.MapAuthEndpoints();
api.MapHouseholdEndpoints();
api.MapAppEndpoints(app.Services.GetRequiredService<AppAddresses>());
api.MapFallback(() => TypedResults.NotFound());

app.MapWebPages();

await app.RunAsync();
