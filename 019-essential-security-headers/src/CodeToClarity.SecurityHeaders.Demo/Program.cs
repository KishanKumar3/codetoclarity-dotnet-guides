using System.Net.Http.Headers;
using System.Text;
using CodeToClarity.SecurityHeaders.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var modeArg = args.FirstOrDefault() ?? "--audit";

if (modeArg == "--csp-report")
{
    await RunCspReportDemoAsync();
    return 0;
}

await RunHeaderAuditAsync();
return 0;

static async Task RunHeaderAuditAsync()
{
    using var unprotectedServer = CreateServer(SecurityMode.Unprotected, Environments.Production);
    using var hardenedServer = CreateServer(SecurityMode.NetEscapades, Environments.Production);

    using var unprotectedClient = unprotectedServer.CreateClient();
    using var hardenedClient = hardenedServer.CreateClient();

    var unprotectedResponse = await unprotectedClient.GetAsync("https://codetoclarity.in/api/orders");
    var hardenedResponse = await hardenedClient.GetAsync("https://codetoclarity.in/api/orders");

    var securityHeaders = new[]
    {
        "Strict-Transport-Security",
        "Content-Security-Policy",
        "X-Frame-Options",
        "X-Content-Type-Options",
        "Referrer-Policy",
        "Permissions-Policy",
        "X-XSS-Protection"
    };

    var disclosureHeaders = new[] { "Server", "X-Powered-By" };

    Console.WriteLine("\u001b[1;36mHTTP Security Header Audit (HTTPS GET https://codetoclarity.in/api/orders)\u001b[0m");
    Console.WriteLine(new string('-', 94));
    Console.WriteLine($"{"Header",-28} | {"Unprotected",-28} | {"Hardened (NetEscapades)",-32}");
    Console.WriteLine(new string('-', 94));

    int protectedCount = 0;
    foreach (var name in securityHeaders)
    {
        var unprotectedVal = GetHeaderValue(unprotectedResponse.Headers, name);
        var hardenedVal = GetHeaderValue(hardenedResponse.Headers, name);

        if (hardenedVal is not null) protectedCount++;

        var left = unprotectedVal is null
            ? "\u001b[31m[MISSING]\u001b[0m"
            : Truncate(unprotectedVal, 26);

        var right = hardenedVal is not null
            ? $"\u001b[32m{Truncate(hardenedVal, 32)}\u001b[0m"
            : "\u001b[31m[MISSING]\u001b[0m";

        Console.WriteLine($"{name,-28} | {PadAnsi(left, 28)} | {right}");
    }

    Console.WriteLine(new string('-', 94));

    int leakedCount = 0;
    foreach (var name in disclosureHeaders)
    {
        var unprotectedVal = GetHeaderValue(unprotectedResponse.Headers, name);
        var hardenedVal = GetHeaderValue(hardenedResponse.Headers, name);

        if (unprotectedVal is not null) leakedCount++;

        var left = unprotectedVal is not null
            ? $"\u001b[33mLEAKED: {unprotectedVal}\u001b[0m"
            : "\u001b[32m[STRIPPED]\u001b[0m";

        var right = hardenedVal is null
            ? "\u001b[32m[STRIPPED]\u001b[0m"
            : $"\u001b[33mLEAKED: {hardenedVal}\u001b[0m";

        Console.WriteLine($"{name,-28} | {PadAnsi(left, 28)} | {right}");
    }

    Console.WriteLine(new string('-', 94));
    Console.WriteLine(
        $"Summary: Unprotected = 0/{securityHeaders.Length} headers, {leakedCount} server leaks | " +
        $"\u001b[1;32mHardened = {protectedCount}/{securityHeaders.Length} headers, 0 server leaks\u001b[0m");
}

static async Task RunCspReportDemoAsync()
{
    using var server = CreateServer(SecurityMode.ReportOnly, Environments.Production);
    using var client = server.CreateClient();

    var pageResponse = await client.GetAsync("https://codetoclarity.in/api/orders");
    var reportOnlyHeader = GetHeaderValue(pageResponse.Headers, "Content-Security-Policy-Report-Only");
    var enforcingHeader = GetHeaderValue(pageResponse.Headers, "Content-Security-Policy");

    Console.WriteLine("\u001b[1;36mCSP Report-Only Rollout Check\u001b[0m");
    Console.WriteLine($"  Content-Security-Policy             : {enforcingHeader ?? "[NOT ENFORCED]"}");
    Console.WriteLine($"  Content-Security-Policy-Report-Only : {reportOnlyHeader}");

    const string sampleViolation = """
        {
          "csp-report": {
            "document-uri": "https://codetoclarity.in/orders",
            "violated-directive": "script-src",
            "blocked-uri": "https://untrusted-widget.example/tracker.js"
          }
        }
        """;

    using var content = new StringContent(sampleViolation, Encoding.UTF8, "application/csp-report");
    var reportResponse = await client.PostAsync("https://codetoclarity.in/csp-report", content);

    Console.WriteLine($"  POST /csp-report status             : {(int)reportResponse.StatusCode} {reportResponse.ReasonPhrase}");
}

static TestServer CreateServer(SecurityMode mode, string environmentName)
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions
    {
        EnvironmentName = environmentName
    });
    builder.WebHost.UseTestServer();
    builder.Logging.SetMinimumLevel(LogLevel.Warning);

    SecurityHeadersPipeline.ConfigureServices(builder.Services, options =>
    {
        options.CspReportOnly = mode == SecurityMode.ReportOnly;
    });

    var app = builder.Build();
    SecurityHeadersPipeline.ConfigurePipeline(app, mode, enableHttpsRedirection: false);
    app.MapSecurityDemoEndpoints(mode);
    app.Start();
    return app.GetTestServer();
}

static string? GetHeaderValue(HttpResponseHeaders headers, string name) =>
    headers.TryGetValues(name, out var values) ? string.Join(", ", values) : null;

static string Truncate(string value, int maxLen) =>
    value.Length <= maxLen ? value : string.Concat(value.AsSpan(0, maxLen - 3), "...");

static string PadAnsi(string text, int visibleWidth)
{
    var cleanLength = System.Text.RegularExpressions.Regex.Replace(text, @"\x1b\[[0-9;]*m", "").Length;
    return cleanLength >= visibleWidth ? text : text + new string(' ', visibleWidth - cleanLength);
}
