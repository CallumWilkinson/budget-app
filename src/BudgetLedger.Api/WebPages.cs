using Microsoft.AspNetCore.HttpOverrides;

namespace BudgetLedger.Api;

/// <summary>
/// Serves the web app from the same address as the API, and tells browsers to be strict with it.
/// </summary>
public static class WebPages
{
    /// <summary>
    /// Fly.io's proxy receives every request first, so the visitor's address and "https" arrive in headers.
    /// They are only believed on Fly.io, because anywhere else a visitor could write them.
    /// </summary>
    /// <param name="app">The app.</param>
    public static void UseFlyProxy(this WebApplication app)
    {
        if (app.Configuration["FLY_APP_NAME"] is null)
        {
            return;
        }

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardedForHeaderName = "Fly-Client-IP",
        };
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        app.UseForwardedHeaders(options);
    }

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
