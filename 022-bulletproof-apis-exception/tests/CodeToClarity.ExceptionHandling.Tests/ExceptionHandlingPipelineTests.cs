using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CodeToClarity.ExceptionHandling.Api.Legacy;
using CodeToClarity.ExceptionHandling.Api.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CodeToClarity.ExceptionHandling.Tests;

public sealed class ExceptionHandlingPipelineTests
{
    [Fact]
    public async Task GetUser_WhenFound_ReturnsOk()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/users/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.Equal("kishan@codetoclarity.in", user.Email);
    }

    [Fact]
    public async Task GetUser_WhenMissing_ReturnsRfc9457ProblemDetails_AndSuppressesFrameworkLog()
    {
        var logStore = new ConcurrentQueue<CapturedLog>();
        await using var factory = new TestApiFactory(logStore);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/users/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = doc.RootElement;
        Assert.Equal("https://datatracker.ietf.org/doc/html/rfc9457", root.GetProperty("type").GetString());
        Assert.Equal(404, root.GetProperty("status").GetInt32());
        Assert.Equal("Resource Not Found", root.GetProperty("title").GetString());
        Assert.Equal("The User with ID 999 was not found.", root.GetProperty("detail").GetString());
        Assert.Equal("/api/users/999", root.GetProperty("instance").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));

        Assert.Contains(logStore, l => l.Category.Contains("GlobalExceptionHandler") && l.Level == LogLevel.Error);
        Assert.DoesNotContain(logStore, l => l.Category.Contains("ExceptionHandlerMiddleware") && l.Level == LogLevel.Error);
    }

    [Fact]
    public async Task RegisterUser_WithInvalidInput_HandledByValidationExceptionHandler()
    {
        var logStore = new ConcurrentQueue<CapturedLog>();
        await using var factory = new TestApiFactory(logStore);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/users/register", new RegisterUserRequest("bad-email", "A"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = doc.RootElement;
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Equal("One or more validation errors occurred.", root.GetProperty("title").GetString());
        Assert.True(root.GetProperty("errors").TryGetProperty("email", out _));
        Assert.True(root.GetProperty("errors").TryGetProperty("fullName", out _));

        // ValidationExceptionHandler stops the chain so GlobalExceptionHandler should not log an error.
        Assert.Contains(logStore, l => l.Category.Contains("ValidationExceptionHandler") && l.Level == LogLevel.Warning);
        Assert.DoesNotContain(logStore, l => l.Category.Contains("GlobalExceptionHandler"));
        Assert.DoesNotContain(logStore, l => l.Category.Contains("ExceptionHandlerMiddleware") && l.Level == LogLevel.Error);
    }

    [Fact]
    public async Task RegisterUser_WithDuplicateEmail_FallsThroughToGlobalHandler()
    {
        var logStore = new ConcurrentQueue<CapturedLog>();
        await using var factory = new TestApiFactory(logStore);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/users/register",
            new RegisterUserRequest("kishan@codetoclarity.in", "Kishan Kumar"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = doc.RootElement;
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Equal("The email address provided is already in use.", root.GetProperty("detail").GetString());
        Assert.Equal("/api/users/register", root.GetProperty("instance").GetString());
    }

    [Fact]
    public async Task AdminEndpoint_WhenUnauthorized_Returns401ProblemDetails()
    {
        await using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/auth/admin");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(401, doc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Unauthorized", doc.RootElement.GetProperty("title").GetString());
        Assert.Equal("An unexpected error occurred. Please contact support.", doc.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task CrashEndpoint_MasksSensitiveError_AndEmitsFrameworkDiagnostics()
    {
        var logStore = new ConcurrentQueue<CapturedLog>();
        await using var factory = new TestApiFactory(logStore);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/orders/crash");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("prod-sql-01", body);
        Assert.DoesNotContain("password=secret", body);

        using var doc = JsonDocument.Parse(body);
        Assert.Equal(500, doc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("An unexpected error occurred. Please contact support.", doc.RootElement.GetProperty("detail").GetString());

        // SuppressDiagnosticsCallback returns false for non-CodeToClarityException, preserving framework logs.
        Assert.Contains(logStore, l => l.Category.Contains("ExceptionHandlerMiddleware") && l.Level == LogLevel.Error);
    }

    [Theory]
    [InlineData(1, HttpStatusCode.OK)]
    [InlineData(999, HttpStatusCode.NotFound)]
    public async Task GetProduct_UsesResultPattern_WithoutThrowing(int productId, HttpStatusCode expectedStatus)
    {
        var logStore = new ConcurrentQueue<CapturedLog>();
        await using var factory = new TestApiFactory(logStore);
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/products/{productId}");

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.DoesNotContain(logStore, l => l.Level == LogLevel.Error);
    }

    [Fact]
    public async Task LegacyMiddleware_ReturnsJson500_WhenResponseHasNotStarted()
    {
        using var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.Configure(app =>
                {
                    app.UseMiddleware<ExceptionHandlingMiddleware>();
                    app.Run(_ => throw new InvalidOperationException("Legacy failure"));
                });
            })
            .StartAsync();

        var client = host.GetTestClient();
        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(500, doc.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Internal server error", doc.RootElement.GetProperty("message").GetString());
    }

    private sealed record CapturedLog(string Category, LogLevel Level, string Message);

    private sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        private readonly ConcurrentQueue<CapturedLog>? _logs;

        public TestApiFactory(ConcurrentQueue<CapturedLog>? logs = null)
        {
            _logs = logs;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            if (_logs is null)
            {
                return;
            }

            builder.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(new RecordingLoggerProvider(_logs));
            });
        }
    }

    private sealed class RecordingLoggerProvider(ConcurrentQueue<CapturedLog> logs) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new RecordingLogger(categoryName, logs);

        public void Dispose() { }

        private sealed class RecordingLogger(string category, ConcurrentQueue<CapturedLog> logs) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                logs.Enqueue(new CapturedLog(category, logLevel, formatter(state, exception)));
            }
        }
    }
}
