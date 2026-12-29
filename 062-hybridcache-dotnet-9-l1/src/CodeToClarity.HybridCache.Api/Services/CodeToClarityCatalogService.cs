namespace CodeToClarity.Catalog;

using Microsoft.Extensions.Caching.Hybrid;

public sealed class CodeToClarityCatalogService(
    HybridCache cache,
    ICatalogRepository repository,
    ILogger<CodeToClarityCatalogService> logger)
{
    public async Task<ProductDto?> GetProductByIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"catalog:product:{productId}";

        var entryOptions = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromHours(2),
            LocalCacheExpiration = TimeSpan.FromMinutes(10)
        };

        var tags = new[] { "catalog:products", $"product:{productId}" };

        logger.LogDebug("Querying HybridCache for key {CacheKey}", cacheKey);

        // Pass the factory's linked token so a single client disconnect never aborts shared work.
        return await cache.GetOrCreateAsync(
            key: cacheKey,
            factory: async cancel =>
            {
                logger.LogInformation("Cache miss on {CacheKey}. Fetching from repository.", cacheKey);
                return await repository.FetchProductAsync(productId, cancel);
            },
            options: entryOptions,
            tags: tags,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<ProductDto>> GetProductsByCategoryAsync(
        string categorySlug,
        CancellationToken cancellationToken = default)
    {
        var normalizedSlug = categorySlug.Trim().ToLowerInvariant();
        var cacheKey = $"catalog:category:{normalizedSlug}";

        var tags = new[] { "catalog:products", $"category:{normalizedSlug}" };

        return await cache.GetOrCreateAsync(
            key: cacheKey,
            factory: async cancel => await repository.FetchByCategoryAsync(normalizedSlug, cancel),
            tags: tags,
            cancellationToken: cancellationToken);
    }
}
