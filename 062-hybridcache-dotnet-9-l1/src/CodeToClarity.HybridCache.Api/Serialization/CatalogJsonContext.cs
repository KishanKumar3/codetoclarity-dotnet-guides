namespace CodeToClarity.Caching;

using System.Text.Json.Serialization;
using CodeToClarity.Catalog;

[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(List<ProductDto>))]
[JsonSerializable(typeof(IReadOnlyList<ProductDto>))]
public partial class CatalogJsonContext : JsonSerializerContext
{
}
