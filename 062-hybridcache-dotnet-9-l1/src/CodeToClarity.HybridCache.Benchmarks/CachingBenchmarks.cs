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
    private const string MemoryHotKey = "bench:hot:mem:1082";
    private const string DistributedHotKey = "bench:hot:dist:1082";
    private const string HybridHotKey = "bench:hot:hybrid:1082";

    private ServiceProvider _provider = null!;
    private IMemoryCache _memoryCache = null!;
    private IDistributedCache _distributedCache = null!;
    private HybridCache _hybridCache = null!;
    private InMemoryCatalogRepository _repository = null!;
    private SemaphoreSlim _dbPool = null!;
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
        _repository = new InMemoryCatalogRepository(TimeSpan.FromMilliseconds(5));
        _dbPool = new SemaphoreSlim(4, 4);

        var seed = (await _repository.FetchProductAsync(ProductId))!;
        _memoryCache.Set(MemoryHotKey, seed, TimeSpan.FromMinutes(30));

        var json = JsonSerializer.SerializeToUtf8Bytes(seed, CatalogJsonContext.Default.ProductDto);
        await _distributedCache.SetAsync(DistributedHotKey, json, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
        });

        await _hybridCache.GetOrCreateAsync(
            HybridHotKey,
            seed,
            static (state, _) => ValueTask.FromResult(state));
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _dbPool.Dispose();
        _provider.Dispose();
    }

    private async Task<ProductDto?> FetchPooledAsync(CancellationToken ct)
    {
        await _dbPool.WaitAsync(ct);
        try
        {
            return await _repository.FetchProductAsync(ProductId, ct);
        }
        finally
        {
            _dbPool.Release();
        }
    }

    [Benchmark(Description = "Hot Hit: IMemoryCache")]
    public ProductDto? HotHit_MemoryCache()
        => _memoryCache.TryGetValue(MemoryHotKey, out ProductDto? product) ? product : null;

    [Benchmark(Description = "Hot Hit: IDistributedCache (Redis)")]
    public async Task<ProductDto?> HotHit_DistributedCache()
    {
        var bytes = await _distributedCache.GetAsync(DistributedHotKey);
        return bytes is null
            ? null
            : JsonSerializer.Deserialize(bytes, CatalogJsonContext.Default.ProductDto);
    }

    [Benchmark(Description = "Hot Hit: HybridCache (L1)")]
    public ValueTask<ProductDto?> HotHit_HybridCache()
        => _hybridCache.GetOrCreateAsync<object?, ProductDto?>(
            HybridHotKey,
            null,
            static (_, _) => ValueTask.FromResult<ProductDto?>(null));

    [Benchmark(Description = "Stampede (64 callers): IMemoryCache")]
    public async Task Stampede_MemoryCache_Uncoordinated()
    {
        var key = $"bench:stampede:mem:{Interlocked.Increment(ref _stampedeEpoch)}";
        var tasks = Enumerable.Range(0, 64).Select(async _ =>
        {
            if (_memoryCache.TryGetValue(key, out ProductDto? cached))
            {
                return cached;
            }

            var fresh = await FetchPooledAsync(CancellationToken.None);
            _memoryCache.Set(key, fresh, TimeSpan.FromMinutes(5));
            return fresh;
        });

        await Task.WhenAll(tasks);
    }

    [Benchmark(Description = "Stampede (64 callers): HybridCache")]
    public async Task Stampede_HybridCache_Protected()
    {
        var key = $"bench:stampede:hyb:{Interlocked.Increment(ref _stampedeEpoch)}";
        var tasks = Enumerable.Range(0, 64).Select(_ =>
            _hybridCache.GetOrCreateAsync(
                key,
                this,
                static (self, cancel) => new ValueTask<ProductDto?>(self.FetchPooledAsync(cancel))).AsTask());

        await Task.WhenAll(tasks);
    }
}
