using System.Net;
using System.Net.Http.Headers;
using System.Text;
using CodeToClarity.SecurityHeaders.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CodeToClarity.SecurityHeaders.Tests;

public sealed class SecurityHeadersTests
{
    [Fact]
    public async Task UnprotectedBaseline_LeaksServerHeaders_AndOmitsSecurityHeaders()
    {
        using var server = CreateServer(SecurityMode.Unprotected, Environments.Production);
        using var client = server.CreateClient();

        var response = await client.GetAsync("https://codetoclarity.in/api/orders");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Kestrel", GetHeader(response.Headers, "Server"));
        Assert.Equal("ASP.NET", GetHeader(response.Headers, "X-Powered-By"));
        Assert.False(response.Headers.Contains("X-Frame-Options"));
        Assert.False(response.Headers.Contains("X-Content-Type-Options"));
        Assert.False(response.Headers.Contains("Content-Security-Policy"));
        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }

    [Theory]
    [InlineData("DENY")]
    [InlineData("SAMEORIGIN")]
    public async Task CustomMiddleware_SetsConfiguredXFrameOptions(string directive)
    {
        using var server = CreateServer(
            SecurityMode.CustomMiddleware,
            Environments.Production,
            options => options.FrameOptions = directive);
        using var client = server.CreateClient();

        var response = await client.GetAsync("https://codetoclarity.in/api/orders");

        Assert.Equal(directive, GetHeader(response.Headers, "X-Frame-Options"));
    }

    [Fact]
    public async Task CustomMiddleware_SetsNoSniffOnUploadedImage()
    {
        using var server = CreateServer(SecurityMode.CustomMiddleware, Environments.Production);
        using var client = server.CreateClient();

        var response = await client.GetAsync("https://codetoclarity.in/uploads/avatar.jpg");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", GetHeader(response.Headers, "X-Content-Type-Options"));
    }

    [Fact]
    public async Task Hsts_IsEmittedOverHttpsInProduction_AndOmittedInDevelopmentOrHttp()
    {
        using var prodServer = CreateServer(SecurityMode.CustomMiddleware, Environments.Production);
        using var prodClient = prodServer.CreateClient();

        var prodHttps = await prodClient.GetAsync("https://codetoclarity.in/api/orders");
        var hsts = GetHeader(prodHttps.Headers, "Strict-Transport-Security");
        Assert.NotNull(hsts);
        Assert.Contains("max-age=31536000", hsts);
        Assert.Contains("includeSubDomains", hsts);
        Assert.Contains("preload", hsts);

        var prodHttp = await prodClient.GetAsync("http://codetoclarity.in/api/orders");
        Assert.False(prodHttp.Headers.Contains("Strict-Transport-Security"));

        using var devServer = CreateServer(SecurityMode.CustomMiddleware, Environments.Development);
        using var devClient = devServer.CreateClient();

        var devHttps = await devClient.GetAsync("https://codetoclarity.in/api/orders");
        Assert.False(devHttps.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task CustomMiddleware_SetsHardenedCspReferrerPermissionsAndDisablesLegacyXss()
    {
        using var server = CreateServer(SecurityMode.CustomMiddleware, Environments.Production);
        using var client = server.CreateClient();

        var response = await client.GetAsync("https://codetoclarity.in/api/orders");

        var csp = GetHeader(response.Headers, "Content-Security-Policy");
        Assert.NotNull(csp);
        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("script-src 'self' https://cdn.jsdelivr.net", csp);
        Assert.Contains("style-src 'self' 'unsafe-inline'", csp);
        Assert.Contains("img-src 'self' data: https:", csp);
        Assert.Contains("font-src 'self'", csp);

        Assert.Equal("0", GetHeader(response.Headers, "X-XSS-Protection"));
        Assert.Equal("strict-origin-when-cross-origin", GetHeader(response.Headers, "Referrer-Policy"));
        Assert.Equal("camera=(), microphone=(), geolocation=()", GetHeader(response.Headers, "Permissions-Policy"));
        Assert.False(response.Headers.Contains("X-Powered-By"));
        Assert.False(response.Headers.Contains("Server"));
    }

    [Fact]
    public async Task ReportOnlyMode_SendsReportOnlyHeader_AndCspReportEndpointAcceptsPayload()
    {
        using var server = CreateServer(
            SecurityMode.ReportOnly,
            Environments.Production,
            options => options.CspReportOnly = true);
        using var client = server.CreateClient();

        var response = await client.GetAsync("https://codetoclarity.in/api/orders");

        Assert.False(response.Headers.Contains("Content-Security-Policy"));
        var reportOnlyCsp = GetHeader(response.Headers, "Content-Security-Policy-Report-Only");
        Assert.NotNull(reportOnlyCsp);
        Assert.Contains("report-uri /csp-report", reportOnlyCsp);

        const string payload = """{"csp-report":{"violated-directive":"script-src","blocked-uri":"https://evil.example/a.js"}}""";
        using var body = new StringContent(payload, Encoding.UTF8, "application/csp-report");
        var reportResponse = await client.PostAsync("https://codetoclarity.in/csp-report", body);

        Assert.Equal(HttpStatusCode.NoContent, reportResponse.StatusCode);
    }

    [Fact]
    public async Task NetEscapadesPolicy_AppliesAllSecurityHeaders_AndStripsServerInfo()
    {
        using var server = CreateServer(SecurityMode.NetEscapades, Environments.Production);
        using var client = server.CreateClient();

        var response = await client.GetAsync("https://codetoclarity.in/api/orders");

        Assert.Equal("DENY", GetHeader(response.Headers, "X-Frame-Options"));
        Assert.Equal("nosniff", GetHeader(response.Headers, "X-Content-Type-Options"));
        Assert.Equal("0", GetHeader(response.Headers, "X-XSS-Protection"));
        Assert.Equal("strict-origin-when-cross-origin", GetHeader(response.Headers, "Referrer-Policy"));

        var permissions = GetHeader(response.Headers, "Permissions-Policy");
        Assert.NotNull(permissions);
        Assert.Contains("camera=()", permissions);
        Assert.Contains("microphone=()", permissions);
        Assert.Contains("geolocation=()", permissions);

        var hsts = GetHeader(response.Headers, "Strict-Transport-Security");
        Assert.NotNull(hsts);
        Assert.Contains("max-age=31536000", hsts);
        Assert.Contains("includeSubDomains", hsts);

        var csp = GetHeader(response.Headers, "Content-Security-Policy");
        Assert.NotNull(csp);
        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("script-src 'self' https://cdn.jsdelivr.net", csp);

        Assert.False(response.Headers.Contains("Server"));
        Assert.False(response.Headers.Contains("X-Powered-By"));
    }

    private static TestServer CreateServer(
        SecurityMode mode,
        string environmentName,
        Action<SecurityHeadersOptions>? configureCustom = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environmentName
        });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        SecurityHeadersPipeline.ConfigureServices(builder.Services, configureCustom);

        var app = builder.Build();
        SecurityHeadersPipeline.ConfigurePipeline(app, mode, enableHttpsRedirection: false);
        app.MapSecurityDemoEndpoints(mode);
        app.Start();
        return app.GetTestServer();
    }

    private static string? GetHeader(HttpResponseHeaders headers, string name) =>
        headers.TryGetValues(name, out var values) ? string.Join(", ", values) : null;
}
