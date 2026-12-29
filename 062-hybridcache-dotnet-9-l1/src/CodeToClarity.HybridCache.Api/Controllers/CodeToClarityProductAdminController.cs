namespace CodeToClarity.Catalog;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;

[ApiController]
[Route("api/catalog")]
public sealed class CodeToClarityProductAdminController(
    HybridCache cache,
    ICatalogRepository repository) : ControllerBase
{
    public sealed record UpdatePriceRequest(decimal NewPrice);

    [HttpPost("products/{productId:int}/price")]
    public async Task<IActionResult> UpdateProductPrice(
        int productId,
        [FromBody] UpdatePriceRequest request,
        CancellationToken cancellationToken)
    {
        await repository.UpdatePriceAsync(productId, request.NewPrice, cancellationToken);
        await cache.RemoveAsync($"catalog:product:{productId}", cancellationToken);
        await cache.RemoveByTagAsync($"product:{productId}", cancellationToken);

        return NoContent();
    }

    [HttpPost("categories/{categorySlug}/purge")]
    public async Task<IActionResult> PurgeCategoryCache(
        string categorySlug,
        CancellationToken cancellationToken)
    {
        var tag = $"category:{categorySlug.Trim().ToLowerInvariant()}";
        await cache.RemoveByTagAsync(tag, cancellationToken);

        return Ok(new { message = $"Invalidated cache entries for tag: {tag}" });
    }
}
