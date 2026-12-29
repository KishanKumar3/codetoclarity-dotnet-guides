namespace CodeToClarity.Benchmarks;

using System.Text.Json;
using BenchmarkDotNet.Attributes;
using CodeToClarity.Caching;
using CodeToClarity.Catalog;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

[MemoryDiagnoser]
public class CachingBenchmarks
{
    private const int ProductId = 1082;
    private const string HotKey = "bench:hot:1082";

    private ServiceProvider _provider = null!;
    private IMemoryCache _memoryCache = null!;
    private IDistributedCache _distributedCache = null!;
    private HybridCache _hybridCache = null!;
    private InMemoryCatalogRepository _repository = null!;
    private int _stampedeEpoch;

    [GlobalSetup]
    public async Task Setup()
    {
        var redisConnection = Environment.GetEnvironmentVariable("REDIS_CONNECTION")
            ?? "localhost:6379,abortConnect=false";

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "CodeToClarityBench:";
        });
        services.AddHybridCache()
            .AddSerializer(new CodeToClarityJsonCacheSerializer<ProductDto>(CatalogJsonContext.Default.ProductDto));

        _provider = services.BuildServiceProvider();
        _memoryCache = _provider.GetRequiredService<IMemoryCache>();
        _distributedCache = _provider.GetRequiredService<IDistributedCache>();
        _hybridCache = _provider.GetRequiredService<HybridCache>();
        _repository = new InMemoryCatalogRepository(TimeSpan.FromMilliseconds(10));

        var seed = (await _repository.FetchProductAsync(ProductId))!;
        _memoryCache.Set(HotKey, seed, TimeSpan.FromMinutes(30));

        var json = JsonSerializer.SerializeToUtf8Bytes(seed, CatalogJsonContext.Default.ProductDto);
        await _distributedCache.SetAsync(HotKey, json, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
        });

        await _hybridCache.GetOrCreateAsync(
            HotKey,
            _ => ValueTask.FromResult(seed));
    }

    [GlobalCleanup]
    public void Cleanup() => _provider.Dispose();

    [Benchmark(Description = "Hot Hit: IMemoryCache")]
    public ProductDto? HotHit_MemoryCache()
        => _memoryCache.TryGetValue(HotKey, out ProductDto? product) ? product : null;

    [Benchmark(Description = "Hot Hit: IDistributedCache (Redis)")]
    public async Task<ProductDto?> HotHit_DistributedCache()
    {
        var bytes = await _distributedCache.GetAsync(HotKey);
        return bytes is null
            ? null
            : JsonSerializer.Deserialize(bytes, CatalogJsonContext.Default.ProductDto);
    }

    [Benchmark(Description = "Hot Hit: HybridCache (L1)")]
    public ValueTask<ProductDto?> HotHit_HybridCache()
        => _hybridCache.GetOrCreateAsync<ProductDto?>(
            HotKey,
            _ => ValueTask.FromResult<ProductDto?>(null));

    [Benchmark(Description = "Stampede (100 callers): IMemoryCache")]
    public async Task Stampede_MemoryCache_Uncoordinated()
    {
        var key = $"bench:stampede:mem:{Interlocked.Increment(ref _stampedeEpoch)}";
        var tasks = Enumerable.Range(0, 100).Select(async _ =>
        {
            if (_memoryCache.TryGetValue(key, out ProductDto? cached))
            {
                return cached;
            }

            var fresh = await _repository.FetchProductAsync(ProductId);
            _memoryCache.Set(key, fresh, TimeSpan.FromMinutes(5));
            return fresh;
        });

        await Task.WhenAll(tasks);
    }

    [Benchmark(Description = "Stampede (100 callers): HybridCache")]
    public async Task Stampede_HybridCache_Protected()
    {
        var key = $"bench:stampede:hyb:{Interlocked.Increment(ref _stampedeEpoch)}";
        var tasks = Enumerable.Range(0, 100).Select(_ =>
            _hybridCache.GetOrCreateAsync(
                key,
                async cancel => await _repository.FetchProductAsync(ProductId, cancel)).AsTask());

        await Task.WhenAll(tasks);
    }
}
