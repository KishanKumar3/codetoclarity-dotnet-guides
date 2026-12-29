namespace CodeToClarity.Catalog;

using System.Collections.Concurrent;

public sealed class InMemoryCatalogRepository(TimeSpan? simulatedDelay = null) : ICatalogRepository
{
    private readonly TimeSpan _delay = simulatedDelay ?? TimeSpan.FromMilliseconds(25);
    private readonly ConcurrentDictionary<int, ProductDto> _products = new(
        new Dictionary<int, ProductDto>
        {
            [1082] = new(1082, "ProBook 16 Studio", "LAP-1082", "laptops", 1899.00m, 14, DateTime.UtcNow),
            [1083] = new(1083, "AirSlate 14 Ultrabook", "LAP-1083", "laptops", 1499.00m, 9, DateTime.UtcNow),
            [2041] = new(2041, "Tactile 75 Mechanical Keyboard", "KEY-2041", "keyboards", 129.99m, 42, DateTime.UtcNow),
        });

    private int _fetchCount;
    private volatile Exception? _nextFault;

    public int FetchCount => Volatile.Read(ref _fetchCount);

    public void InjectNextFault(Exception exception) => _nextFault = exception;

    public void ResetFetchCount() => Interlocked.Exchange(ref _fetchCount, 0);

    public async Task<ProductDto?> FetchProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _fetchCount);

        if (_delay > TimeSpan.Zero)
        {
            await Task.Delay(_delay, cancellationToken);
        }

        var fault = Interlocked.Exchange(ref _nextFault, null);
        if (fault is not null)
        {
            throw fault;
        }

        return _products.TryGetValue(productId, out var product) ? product : null;
    }

    public async Task<IReadOnlyList<ProductDto>> FetchByCategoryAsync(
        string categorySlug,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _fetchCount);

        if (_delay > TimeSpan.Zero)
        {
            await Task.Delay(_delay, cancellationToken);
        }

        return _products.Values
            .Where(p => string.Equals(p.CategorySlug, categorySlug, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Id)
            .ToArray();
    }

    public Task UpdatePriceAsync(int productId, decimal newPrice, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _products.AddOrUpdate(
            productId,
            _ => throw new KeyNotFoundException($"Product {productId} was not found."),
            (_, existing) => existing with { Price = newPrice, UpdatedAtUtc = DateTime.UtcNow });

        return Task.CompletedTask;
    }
}
