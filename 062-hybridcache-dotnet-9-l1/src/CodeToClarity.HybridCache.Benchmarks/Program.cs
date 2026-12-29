using System.Diagnostics;
using System.Text.Json;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Validators;
using CodeToClarity.Benchmarks;
using CodeToClarity.Caching;
using CodeToClarity.Catalog;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

if (args.Contains("--demo"))
{
    await RunStampedeComparisonDemoAsync();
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

    var summary = BenchmarkRunner.Run<CachingBenchmarks>(config);
    ConsoleLogger.Default.WriteLineHeader($"BenchmarkDotNet v0.14.0, {Environment.OSVersion}, .NET {Environment.Version}");
    MarkdownExporter.Console.ExportToLog(summary, ConsoleLogger.Default);
    return;
}

BenchmarkSwitcher.FromAssembly(typeof(CachingBenchmarks).Assembly).Run(args);

static async Task RunStampedeComparisonDemoAsync()
{
    const int concurrentCallers = 500;
    const int productId = 1082;
    var redisConnection = Environment.GetEnvironmentVariable("REDIS_CONNECTION") ?? "localhost:6379,abortConnect=false";

    var services = new ServiceCollection();
    services.AddLogging();
    services.AddMemoryCache();
    services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "CodeToClarityDemo:";
    });
    services.AddHybridCache(options =>
    {
        options.DefaultEntryOptions = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromMinutes(30),
            LocalCacheExpiration = TimeSpan.FromMinutes(5)
        };
    })
    .AddSerializer(new CodeToClarityJsonCacheSerializer<ProductDto>(CatalogJsonContext.Default.ProductDto));

    await using var provider = services.BuildServiceProvider();
    var memoryCache = provider.GetRequiredService<IMemoryCache>();
    var distributedCache = provider.GetRequiredService<IDistributedCache>();
    var hybridCache = provider.GetRequiredService<HybridCache>();
    var repository = new InMemoryCatalogRepository(TimeSpan.FromMilliseconds(35));

    Console.WriteLine($"Simulating {concurrentCallers} concurrent requests on an expired key (DB delay: 35 ms)");
    Console.WriteLine();

    repository.ResetFetchCount();
    var sw = Stopwatch.StartNew();
    var memKey = $"demo:mem:{Guid.NewGuid():N}";
    await Task.WhenAll(Enumerable.Range(0, concurrentCallers).Select(async _ =>
    {
        if (memoryCache.TryGetValue(memKey, out ProductDto? cached) && cached is not null)
        {
            return cached;
        }
        var item = await repository.FetchProductAsync(productId);
        memoryCache.Set(memKey, item, TimeSpan.FromMinutes(5));
        return item;
    }));
    sw.Stop();
    Console.WriteLine($"[IMemoryCache - Uncoordinated]     DB Calls: {repository.FetchCount,4} | Elapsed: {sw.ElapsedMilliseconds,4} ms");

    repository.ResetFetchCount();
    sw.Restart();
    var distKey = $"demo:dist:{Guid.NewGuid():N}";
    await Task.WhenAll(Enumerable.Range(0, concurrentCallers).Select(async _ =>
    {
        var raw = await distributedCache.GetAsync(distKey);
        if (raw is not null)
        {
            return JsonSerializer.Deserialize(raw, CatalogJsonContext.Default.ProductDto);
        }
        var item = await repository.FetchProductAsync(productId);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(item!, CatalogJsonContext.Default.ProductDto);
        await distributedCache.SetAsync(distKey, bytes);
        return item;
    }));
    sw.Stop();
    Console.WriteLine($"[IDistributedCache - Uncoordinated] DB Calls: {repository.FetchCount,4} | Elapsed: {sw.ElapsedMilliseconds,4} ms");

    repository.ResetFetchCount();
    sw.Restart();
    var hybridKey = $"demo:hybrid:{Guid.NewGuid():N}";
    await Task.WhenAll(Enumerable.Range(0, concurrentCallers).Select(_ =>
        hybridCache.GetOrCreateAsync(
            hybridKey,
            async cancel => await repository.FetchProductAsync(productId, cancel)).AsTask()));
    sw.Stop();
    Console.WriteLine($"[HybridCache - Mutex Protected]    DB Calls: {repository.FetchCount,4} | Elapsed: {sw.ElapsedMilliseconds,4} ms");
}
