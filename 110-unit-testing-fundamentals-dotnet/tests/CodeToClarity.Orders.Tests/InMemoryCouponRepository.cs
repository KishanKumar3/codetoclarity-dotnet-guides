using CodeToClarity.Orders;

namespace CodeToClarity.Orders.Tests;

internal sealed class InMemoryCouponRepository : ICouponRepository
{
    private readonly Dictionary<string, Coupon> _coupons = new(StringComparer.OrdinalIgnoreCase);

    public void Add(Coupon coupon) => _coupons[coupon.Code] = coupon;

    public Task<Coupon?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        _coupons.TryGetValue(code, out Coupon? coupon);
        return Task.FromResult(coupon);
    }
}
