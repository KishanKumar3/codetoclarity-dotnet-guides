using CodeToClarity.Caching;
using CodeToClarity.Catalog;
using Microsoft.Extensions.Caching.Hybrid;

var builder = WebApplication.CreateBuilder(args);

var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "CodeToClarity:";
    });
}

builder.Services.AddHybridCache(options =>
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

builder.Services.AddSingleton<ICatalogRepository, InMemoryCatalogRepository>();
builder.Services.AddScoped<CodeToClarityCatalogService>();
builder.Services.AddControllers();

var app = builder.Build();

app.MapGet("/api/catalog/products/{id:int}", async (
    int id,
    CodeToClarityCatalogService catalog,
    CancellationToken ct) =>
{
    var product = await catalog.GetProductByIdAsync(id, ct);
    return product is not null ? Results.Ok(product) : Results.NotFound();
});

app.MapGet("/api/catalog/categories/{slug}", async (
    string slug,
    CodeToClarityCatalogService catalog,
    CancellationToken ct) =>
{
    var items = await catalog.GetProductsByCategoryAsync(slug, ct);
    return Results.Ok(items);
});

app.MapControllers();

app.Run();

public partial class Program;
