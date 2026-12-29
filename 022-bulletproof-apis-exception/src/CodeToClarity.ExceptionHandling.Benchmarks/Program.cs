using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Validators;
using CodeToClarity.ExceptionHandling.Api;
using CodeToClarity.ExceptionHandling.Api.Models;
using CodeToClarity.ExceptionHandling.Benchmarks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using MsILogger = Microsoft.Extensions.Logging.ILogger;

if (args.Contains("--demo"))
{
    await RunPipelineDemoAsync();
    return;
}

if (args.Contains("--summary"))
{
    var config = ManualConfig.CreateEmpty()
        .AddJob(Job.ShortRun)
        .AddColumnProvider(DefaultColumnProviders.Instance)
        .AddDiagnoser(MemoryDiagnoser.Default)
        .AddValidator(JitOptimizationsValidator.DontFailOnError)
        .AddLogger(NullLogger.Instance);

    var summary = BenchmarkRunner.Run<ExceptionVsResultBenchmarks>(config);
    ConsoleLogger.Default.WriteLineHeader(
        $"BenchmarkDotNet v0.14.0, {Environment.OSVersion}, .NET {Environment.Version}");
    MarkdownExporter.Console.ExportToLog(summary, ConsoleLogger.Default);
    return;
}

BenchmarkSwitcher.FromAssembly(typeof(ExceptionVsResultBenchmarks).Assembly).Run(args);

static async Task RunPipelineDemoAsync()
{
    var logs = new ConcurrentQueue<(string Category, LogLevel Level)>();
    await using var factory = new DemoApiFactory(logs);
    using var client = factory.CreateClient();

    Console.WriteLine(".NET 10 IExceptionHandler + SuppressDiagnosticsCallback Live Verification");
    Console.WriteLine(new string('-', 92));

    await ProbeAsync("GET  /api/users/999", () => client.GetAsync("/api/users/999"), logs);
    await ProbeAsync(
        "POST /api/users/register (invalid)",
        () => client.PostAsJsonAsync("/api/users/register", new RegisterUserRequest("bad", "A")),
        logs);
    await ProbeAsync(
        "POST /api/users/register (duplicate)",
        () => client.PostAsJsonAsync("/api/users/register", new RegisterUserRequest("kishan@codetoclarity.in", "Kishan")),
        logs);
    await ProbeAsync("GET  /api/orders/crash", () => client.GetAsync("/api/orders/crash"), logs);
    await ProbeAsync("GET  /api/products/999 (Result<T>)", () => client.GetAsync("/api/products/999"), logs);
}

static async Task ProbeAsync(
    string label,
    Func<Task<HttpResponseMessage>> send,
    ConcurrentQueue<(string Category, LogLevel Level)> logs)
{
    while (logs.TryDequeue(out _)) { }

    using var response = await send();
    var body = await response.Content.ReadAsStringAsync();

    var fwErrors = logs.Count(l => l.Category.Contains("ExceptionHandlerMiddleware") && l.Level == LogLevel.Error);
    var handler = logs.FirstOrDefault(l =>
        l.Category.Contains("ExceptionHandler") && !l.Category.Contains("Middleware")).Category;
    var handlerName = string.IsNullOrEmpty(handler) ? "None (Result<T>)" : handler.Split('.').Last();

    string detailOrError = body;
    try
    {
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("detail", out var detail))
        {
            detailOrError = detail.GetString() ?? body;
        }
        else if (doc.RootElement.TryGetProperty("error", out var err))
        {
            detailOrError = err.GetString() ?? body;
        }
    }
    catch (JsonException) { }

    Console.WriteLine($"{label,-36} | {(int)response.StatusCode} | Handler: {handlerName,-26} | FW ErrLogs: {fwErrors}");
    Console.WriteLine($"  detail: {detailOrError}");
}

file sealed class DemoApiFactory(ConcurrentQueue<(string Category, LogLevel Level)> logs)
    : WebApplicationFactory<ApiMarker>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(AppContext.BaseDirectory);
        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddProvider(new CapturingProvider(logs));
        });
    }

    private sealed class CapturingProvider(ConcurrentQueue<(string Category, LogLevel Level)> logs)
        : ILoggerProvider
    {
        public MsILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, logs);
        public void Dispose() { }
    }

    private sealed class CapturingLogger(string category, ConcurrentQueue<(string Category, LogLevel Level)> logs)
        : MsILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => logs.Enqueue((category, logLevel));
    }
}
