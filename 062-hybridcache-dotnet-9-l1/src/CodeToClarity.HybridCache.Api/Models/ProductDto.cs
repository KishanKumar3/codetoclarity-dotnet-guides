namespace CodeToClarity.Catalog;

public sealed record ProductDto(
    int Id,
    string Name,
    string Sku,
    string CategorySlug,
    decimal Price,
    int AvailableStock,
    DateTime UpdatedAtUtc);
