namespace CodeToClarity.HybridCache.Tests;

using System.Buffers;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using CodeToClarity.Caching;
using CodeToClarity.Catalog;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public sealed class HybridCacheBehaviorTests
{
    private static ServiceProvider BuildCacheProvider(
        InMemoryCatalogRepository repository,
        string? redisConnection = null,
        string instancePrefix = "CodeToClarityTest:")
    {
        var services = new ServiceCollection();
        services.AddLogging();

        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = instancePrefix;
            });
        }

        services.AddHybridCache(options =>
        {
            options.MaximumPayloadBytes = 1024 * 1024 * 2;
            options.MaximumKeyLength = 512;
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(60),
                LocalCacheExpiration = TimeSpan.FromMinutes(5)
            };
        })
        .AddSerializer(new CodeToClarityJsonCacheSerializer<ProductDto>(CatalogJsonContext.Default.ProductDto))
        .AddSerializer(new CodeToClarityJsonCacheSerializer<IReadOnlyList<ProductDto>>(CatalogJsonContext.Default.IReadOnlyListProductDto));

        services.AddSingleton<ICatalogRepository>(repository);
        services.AddScoped<CodeToClarityCatalogService>();
        return services.BuildServiceProvider();
    }

    private static async Task<bool> IsRedisReachableAsync()
    {
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", 6379).WaitAsync(TimeSpan.FromMilliseconds(400));
            return client.Connected;
        }
        catch
        {
            return false;
        }
    }

    [Fact]
    public async Task StampedeProtection_ExecutesFactoryOnce_For500ConcurrentCallers()
    {
        var repository = new InMemoryCatalogRepository(TimeSpan.FromMilliseconds(40));
        await using var provider = BuildCacheProvider(repository);
        var service = provider.GetRequiredService<CodeToClarityCatalogService>();

        var tasks = Enumerable.Range(0, 500)
            .Select(_ => service.GetProductByIdAsync(1082));

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, repository.FetchCount);
        Assert.All(results, item =>
        {
            Assert.NotNull(item);
            Assert.Equal("LAP-1082", item!.Sku);
        });
    }

    [Fact]
    public async Task TagInvalidation_PurgesTargetedCategory_WithoutEvictingUnrelatedKeys()
    {
        var repository = new InMemoryCatalogRepository(TimeSpan.Zero);
        await using var provider = BuildCacheProvider(repository);
        var service = provider.GetRequiredService<CodeToClarityCatalogService>();
        var cache = provider.GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();

        await service.GetProductsByCategoryAsync("laptops");
        await service.GetProductsByCategoryAsync("keyboards");
        Assert.Equal(2, repository.FetchCount);

        // Repeat reads come from L1 memory without hitting the repository.
        await service.GetProductsByCategoryAsync("laptops");
        await service.GetProductsByCategoryAsync("keyboards");
        Assert.Equal(2, repository.FetchCount);

        await cache.RemoveByTagAsync("category:laptops");

        await service.GetProductsByCategoryAsync("laptops");
        await service.GetProductsByCategoryAsync("keyboards");

        // Only the invalidated "laptops" tag re-queries the repository.
        Assert.Equal(3, repository.FetchCount);
    }

    [Fact]
    public async Task FaultResiliency_DoesNotCacheTransientFactoryExceptions()
    {
        var repository = new InMemoryCatalogRepository(TimeSpan.Zero);
        repository.InjectNextFault(new TimeoutException("Simulated primary DB timeout"));

        await using var provider = BuildCacheProvider(repository);
        var service = provider.GetRequiredService<CodeToClarityCatalogService>();

        await Assert.ThrowsAsync<TimeoutException>(() => service.GetProductByIdAsync(1082));

        var recovered = await service.GetProductByIdAsync(1082);
        Assert.NotNull(recovered);
        Assert.Equal(1082, recovered!.Id);
        Assert.Equal(2, repository.FetchCount);
    }

    [Fact]
    public async Task LinkedCancellationToken_PreventsSingleClientAbortFromCancelingSharedFactory()
    {
        var repository = new InMemoryCatalogRepository(TimeSpan.FromMilliseconds(120));
        await using var provider = BuildCacheProvider(repository);
        var cache = provider.GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();

        using var caller1Cts = new CancellationTokenSource();
        var key = $"catalog:cancel-test:{Guid.NewGuid():N}";

        var caller1Task = cache.GetOrCreateAsync(
            key,
            async cancel => await repository.FetchProductAsync(1082, cancel),
            cancellationToken: caller1Cts.Token).AsTask();

        var caller2Task = cache.GetOrCreateAsync(
            key,
            async cancel => await repository.FetchProductAsync(1082, cancel),
            cancellationToken: CancellationToken.None).AsTask();

        // Caller 1 disconnects after 20ms while the 120ms DB query is in flight.
        await Task.Delay(20);
        caller1Cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => caller1Task);

        var caller2Result = await caller2Task;
        Assert.NotNull(caller2Result);
        Assert.Equal(1, repository.FetchCount);
    }

    [Fact]
    public void CustomAotSerializer_RoundTripsProductDto_ViaPooledBufferWriter()
    {
        var serializer = new CodeToClarityJsonCacheSerializer<ProductDto>(CatalogJsonContext.Default.ProductDto);
        var original = new ProductDto(1082, "ProBook 16 Studio", "LAP-1082", "laptops", 1899.00m, 14, DateTime.UtcNow);

        var buffer = new ArrayBufferWriter<byte>();
        serializer.Serialize(original, buffer);

        var sequence = new ReadOnlySequence<byte>(buffer.WrittenMemory);
        var deserialized = serializer.Deserialize(sequence);

        Assert.Equal(original, deserialized);
    }

    [Fact]
    public async Task RedisL2_SharesCachedEntryAcrossIndependentApplicationInstances()
    {
        if (!await IsRedisReachableAsync())
        {
            return;
        }

        var prefix = $"CodeToClarityL2:{Guid.NewGuid():N}:";
        var key = "catalog:product:1082";

        var podARepo = new InMemoryCatalogRepository(TimeSpan.Zero);
        await using var podA = BuildCacheProvider(podARepo, "127.0.0.1:6379", prefix);
        var podACache = podA.GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();

        var podBRepo = new InMemoryCatalogRepository(TimeSpan.Zero);
        await using var podB = BuildCacheProvider(podBRepo, "127.0.0.1:6379", prefix);
        var podBCache = podB.GetRequiredService<Microsoft.Extensions.Caching.Hybrid.HybridCache>();

        var fromPodA = await podACache.GetOrCreateAsync(
            key,
            async cancel => await podARepo.FetchProductAsync(1082, cancel));

        // HybridCache updates L1 and releases callers before completing the L2 write asynchronously.
        var podBL2 = podB.GetRequiredService<IDistributedCache>();
        byte[]? persisted = null;
        for (var attempt = 0; attempt < 40 && persisted is null; attempt++)
        {
            persisted = await podBL2.GetAsync(key);
            if (persisted is null)
            {
                await Task.Delay(25);
            }
        }
        Assert.NotNull(persisted);

        // Pod B starts with an empty L1 RAM cache and must hydrate directly from Redis L2.
        var fromPodB = await podBCache.GetOrCreateAsync(
            key,
            async cancel => await podBRepo.FetchProductAsync(1082, cancel));

        Assert.Equal(1, podARepo.FetchCount);
        Assert.Equal(0, podBRepo.FetchCount);
        Assert.Equal(fromPodA?.Sku, fromPodB?.Sku);
    }

    [Fact]
    public async Task HttpEndpoints_CacheReadsAndPurgeOnPriceUpdate()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
                builder.ConfigureLogging(logging => logging.ClearProviders()));
        using var client = factory.CreateClient();

        var initial = await client.GetFromJsonAsync<ProductDto>("/api/catalog/products/1082");
        Assert.NotNull(initial);
        Assert.Equal(1899.00m, initial!.Price);

        var updateResponse = await client.PostAsJsonAsync(
            "/api/catalog/products/1082/price",
            new CodeToClarityProductAdminController.UpdatePriceRequest(1749.00m));
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        var refreshed = await client.GetFromJsonAsync<ProductDto>("/api/catalog/products/1082");
        Assert.NotNull(refreshed);
        Assert.Equal(1749.00m, refreshed!.Price);
    }
}
