using CodeToClarity.Orders;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace CodeToClarity.Orders.Tests;

public sealed class OrderPricingServiceTests
{
    [Fact]
    public async Task CalculateTotalAsync_SingleItemWithoutCoupon_ReturnsExactSubtotal()
    {
        // Arrange
        var repository = new InMemoryCouponRepository();
        var service = new OrderPricingService(repository);

        // Act
        OrderPricingResult result = await service.CalculateTotalAsync(
            unitPrice: 49.50m,
            quantity: 2);

        // Assert
        Assert.Equal(99.00m, result.Subtotal);
        Assert.Equal(0m, result.LoyaltyDiscount);
        Assert.Equal(0m, result.CouponDiscount);
        Assert.Equal(99.00m, result.FinalTotal);
    }

    [Fact]
    public async Task CalculateTotalAsync_ZeroQuantity_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var repository = new InMemoryCouponRepository();
        var service = new OrderPricingService(repository);

        // Act
        Task<OrderPricingResult> act() => service.CalculateTotalAsync(
            unitPrice: 25.00m,
            quantity: 0);

        // Assert
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(act);
        Assert.Equal("quantity", exception.ParamName);
    }

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        // Arrange
        ICouponRepository repository = null!;

        // Act
        OrderPricingService act() => new(repository);

        // Assert
        var exception = Assert.Throws<ArgumentNullException>(act);
        Assert.Equal("couponRepository", exception.ParamName);
    }

    [Theory]
    [InlineData(100.00, 1, 100.00, 0.00, 100.00)]
    [InlineData(100.00, 4, 400.00, 0.00, 400.00)]
    [InlineData(100.00, 5, 500.00, 25.00, 475.00)]
    [InlineData(100.00, 9, 900.00, 45.00, 855.00)]
    [InlineData(100.00, 10, 1000.00, 100.00, 900.00)]
    public async Task CalculateTotalAsync_LoyaltyTiers_AppliesExpectedTierDiscount(
        decimal unitPrice,
        int quantity,
        decimal expectedSubtotal,
        decimal expectedLoyaltyDiscount,
        decimal expectedFinalTotal)
    {
        // Arrange
        var repository = new InMemoryCouponRepository();
        var service = new OrderPricingService(repository);

        // Act
        OrderPricingResult result = await service.CalculateTotalAsync(unitPrice, quantity);

        // Assert
        Assert.Equal(expectedSubtotal, result.Subtotal);
        Assert.Equal(expectedLoyaltyDiscount, result.LoyaltyDiscount);
        Assert.Equal(expectedFinalTotal, result.FinalTotal);
    }

    [Theory]
    [InlineData(-0.01, 1, "unitPrice")]
    [InlineData(10.00, 0, "quantity")]
    [InlineData(10.00, -5, "quantity")]
    public async Task CalculateTotalAsync_InvalidInputs_ThrowsArgumentOutOfRange(
        decimal unitPrice,
        int quantity,
        string expectedParamName)
    {
        // Arrange
        var repository = new InMemoryCouponRepository();
        var service = new OrderPricingService(repository);

        // Act
        Task<OrderPricingResult> act() => service.CalculateTotalAsync(unitPrice, quantity);

        // Assert
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(act);
        Assert.Equal(expectedParamName, exception.ParamName);
    }

    [Fact]
    public async Task CalculateTotalAsync_ValidCouponWithWhitespace_NormalizesCodeAndAppliesDiscount()
    {
        // Arrange
        var fixedNow = new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);
        var fakeClock = new FakeTimeProvider(fixedNow);
        var repository = Substitute.For<ICouponRepository>();

        repository
            .GetByCodeAsync("SAVE20", Arg.Any<CancellationToken>())
            .Returns(new Coupon(
                Code: "SAVE20",
                DiscountPercentage: 0.20m,
                ExpiresAtUtc: fixedNow.AddDays(3),
                IsActive: true));

        var service = new OrderPricingService(repository, fakeClock);

        // Act
        OrderPricingResult result = await service.CalculateTotalAsync(
            unitPrice: 100.00m,
            quantity: 10,
            couponCode: "  save20  ");

        // Assert
        Assert.Equal(100.00m, result.LoyaltyDiscount);
        Assert.Equal(180.00m, result.CouponDiscount);
        Assert.Equal(720.00m, result.FinalTotal);
    }

    [Fact]
    public async Task CalculateTotalAsync_ExpiredCoupon_IgnoresDiscount()
    {
        // Arrange
        var fixedNow = new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);
        var fakeClock = new FakeTimeProvider(fixedNow);
        var repository = Substitute.For<ICouponRepository>();

        repository
            .GetByCodeAsync("EXPIRED10", Arg.Any<CancellationToken>())
            .Returns(new Coupon(
                Code: "EXPIRED10",
                DiscountPercentage: 0.10m,
                ExpiresAtUtc: fixedNow.AddMinutes(-1),
                IsActive: true));

        var service = new OrderPricingService(repository, fakeClock);

        // Act
        OrderPricingResult result = await service.CalculateTotalAsync(
            unitPrice: 100.00m,
            quantity: 2,
            couponCode: "EXPIRED10");

        // Assert
        Assert.Equal(0m, result.CouponDiscount);
        Assert.Equal(200.00m, result.FinalTotal);
    }

    [Fact]
    public async Task CalculateTotalAsync_InactiveCoupon_IgnoresDiscount()
    {
        // Arrange
        var fixedNow = new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);
        var fakeClock = new FakeTimeProvider(fixedNow);
        var repository = Substitute.For<ICouponRepository>();

        repository
            .GetByCodeAsync("PAUSED15", Arg.Any<CancellationToken>())
            .Returns(new Coupon(
                Code: "PAUSED15",
                DiscountPercentage: 0.15m,
                ExpiresAtUtc: fixedNow.AddDays(5),
                IsActive: false));

        var service = new OrderPricingService(repository, fakeClock);

        // Act
        OrderPricingResult result = await service.CalculateTotalAsync(
            unitPrice: 100.00m,
            quantity: 2,
            couponCode: "PAUSED15");

        // Assert
        Assert.Equal(0m, result.CouponDiscount);
        Assert.Equal(200.00m, result.FinalTotal);
    }

    [Fact]
    public async Task CalculateTotalAsync_ClockAdvancesPastExpiration_IgnoresDiscount()
    {
        // Arrange
        var fixedNow = new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);
        var fakeClock = new FakeTimeProvider(fixedNow);
        var repository = new InMemoryCouponRepository();
        repository.Add(new Coupon(
            Code: "FLASH25",
            DiscountPercentage: 0.25m,
            ExpiresAtUtc: fixedNow.AddHours(1),
            IsActive: true));

        var service = new OrderPricingService(repository, fakeClock);

        // Act
        OrderPricingResult activeResult = await service.CalculateTotalAsync(100.00m, 1, "FLASH25");
        fakeClock.Advance(TimeSpan.FromHours(2));
        OrderPricingResult expiredResult = await service.CalculateTotalAsync(100.00m, 1, "FLASH25");

        // Assert
        Assert.Equal(75.00m, activeResult.FinalTotal);
        Assert.Equal(100.00m, expiredResult.FinalTotal);
    }
}
