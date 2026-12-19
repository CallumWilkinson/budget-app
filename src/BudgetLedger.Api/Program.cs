using BudgetLedger.Application.About;
using BudgetLedger.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Budget")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Budget' is missing.");

builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapGet("/api/info", GetAppInfo.Execute);

await app.RunAsync();
