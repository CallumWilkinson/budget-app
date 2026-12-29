namespace BudgetLedger.Api;

/// <summary>
/// Serves the web app from the same address as the API, and tells browsers to be strict with it.
/// </summary>
public static class WebPages
{
    public static void UseWebPages(this WebApplication app)
    {
        app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = "default-src 'self'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "no-referrer";

            return next(context);
        });
        app.UseStaticFiles(WithFreshness);
    }

    /// <summary>
    /// Every address that isn't a file or part of the API opens the web app.
    /// </summary>
    /// <param name="app">The app.</param>
    public static void MapWebPages(this WebApplication app) => app.MapFallbackToFile("index.html", WithFreshness).AllowAnonymous();

    /// <summary>
    /// Browsers may keep a copy, but must ask whether it changed, so an update shows up straight away.
    /// </summary>
    private static StaticFileOptions WithFreshness { get; } = new()
    {
        OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache",
    };
}
