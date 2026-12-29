namespace CodeToClarity.Catalog;

public interface ICatalogRepository
{
    int FetchCount { get; }
    Task<ProductDto?> FetchProductAsync(int productId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductDto>> FetchByCategoryAsync(string categorySlug, CancellationToken cancellationToken = default);
    Task UpdatePriceAsync(int productId, decimal newPrice, CancellationToken cancellationToken = default);
}
