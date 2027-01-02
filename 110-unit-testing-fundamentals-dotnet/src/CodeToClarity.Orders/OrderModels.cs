namespace CodeToClarity.Orders;

public sealed record Coupon(
    string Code,
    decimal DiscountPercentage,
    DateTimeOffset ExpiresAtUtc,
    bool IsActive);

public interface ICouponRepository
{
    Task<Coupon?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}

public sealed record OrderPricingResult(
    decimal Subtotal,
    decimal LoyaltyDiscount,
    decimal CouponDiscount,
    decimal FinalTotal);
