using Microsoft.Extensions.Options;

namespace CodeToClarity.SecurityHeaders.Api;

public sealed class SecurityHeadersOptions
{
    public string FrameOptions { get; set; } = "DENY";
    public bool CspReportOnly { get; set; }
    public string ContentSecurityPolicy { get; set; } =
        "default-src 'self'; " +
        "script-src 'self' https://cdn.jsdelivr.net; " +
        "style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data: https:; " +
        "font-src 'self'; " +
        "report-uri /csp-report;";
}

public sealed class SecurityHeadersMiddleware(
    RequestDelegate next,
    IOptions<SecurityHeadersOptions> options)
{
    private readonly SecurityHeadersOptions _options = options.Value;

    public async Task InvokeAsync(HttpContext context)
    {
        // OnStarting runs right before headers flush to the wire, letting us strip headers added downstream.
        // Kestrel's own Server header still requires options.AddServerHeader = false in ConfigureKestrel.
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;

            headers["X-Frame-Options"] = _options.FrameOptions;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-XSS-Protection"] = "0";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

            var cspHeaderName = _options.CspReportOnly
                ? "Content-Security-Policy-Report-Only"
                : "Content-Security-Policy";
            headers[cspHeaderName] = _options.ContentSecurityPolicy;

            headers.Remove("X-Powered-By");
            headers.Remove("Server");

            return Task.CompletedTask;
        });

        await next(context);
    }
}
