namespace CodeToClarity.Orders;

public sealed class OrderPricingService
{
    private readonly ICouponRepository _couponRepository;
    private readonly TimeProvider _timeProvider;

    public OrderPricingService(
        ICouponRepository couponRepository,
        TimeProvider? timeProvider = null)
    {
        _couponRepository = couponRepository ?? throw new ArgumentNullException(nameof(couponRepository));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<OrderPricingResult> CalculateTotalAsync(
        decimal unitPrice,
        int quantity,
        string? couponCode = null,
        CancellationToken cancellationToken = default)
    {
        if (unitPrice < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");
        }

        if (quantity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");
        }

        decimal subtotal = unitPrice * quantity;
        decimal loyaltyRate = quantity switch
        {
            >= 10 => 0.10m,
            >= 5 => 0.05m,
            _ => 0m
        };

        decimal loyaltyDiscount = decimal.Round(subtotal * loyaltyRate, 2, MidpointRounding.AwayFromZero);
        decimal afterLoyalty = subtotal - loyaltyDiscount;
        decimal couponDiscount = 0m;

        if (!string.IsNullOrWhiteSpace(couponCode))
        {
            string normalizedCode = couponCode.Trim().ToUpperInvariant();
            Coupon? coupon = await _couponRepository.GetByCodeAsync(normalizedCode, cancellationToken);

            if (coupon is not null && coupon.IsActive && coupon.ExpiresAtUtc > _timeProvider.GetUtcNow())
            {
                couponDiscount = decimal.Round(
                    afterLoyalty * coupon.DiscountPercentage,
                    2,
                    MidpointRounding.AwayFromZero);
            }
        }

        decimal finalTotal = Math.Max(0m, afterLoyalty - couponDiscount);
        return new OrderPricingResult(subtotal, loyaltyDiscount, couponDiscount, finalTotal);
    }
}
