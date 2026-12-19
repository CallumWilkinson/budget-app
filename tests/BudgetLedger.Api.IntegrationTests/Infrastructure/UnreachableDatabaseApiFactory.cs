using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BudgetLedger.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real API against a database address where nothing listens, so every connection is refused.
/// </summary>
public sealed class UnreachableDatabaseApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Budget", "Host=127.0.0.1;Port=1;Database=budget;Username=budget;Timeout=1");
}
