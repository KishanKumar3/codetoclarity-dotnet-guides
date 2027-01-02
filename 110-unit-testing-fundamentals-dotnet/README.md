# Unit Testing Fundamentals in .NET: xUnit, AAA & Mocking

Runnable companion project for [Unit Testing Fundamentals in .NET: xUnit, AAA & Mocking](https://www.codetoclarity.in/read/unit-testing-fundamentals-dotnet-xunit-mocking-beginners).

## Concept-to-Code Map

| Blog Section / Concept | Implementation |
| :--- | :--- |
| Domain records and repository abstraction (`Coupon`, `ICouponRepository`, `OrderPricingResult`) | [`OrderModels.cs`](./src/CodeToClarity.Orders/OrderModels.cs) |
| Loyalty tiers, input guards, coupon normalization, and `TimeProvider` expiry checks | [`OrderPricingService.cs`](./src/CodeToClarity.Orders/OrderPricingService.cs) |
| Hand-rolled in-memory repository fake (no mocking library) | [`InMemoryCouponRepository.cs`](./tests/CodeToClarity.Orders.Tests/InMemoryCouponRepository.cs) |
| AAA `[Fact]` tests, `[Theory]` + `[InlineData]` boundaries, `NSubstitute` stubs, and `FakeTimeProvider` clock progression | [`OrderPricingServiceTests.cs`](./tests/CodeToClarity.Orders.Tests/OrderPricingServiceTests.cs) |

## Prerequisites

- .NET 9.0 SDK

## Quickstart

```bash
dotnet restore
dotnet build -c Release --nologo
dotnet test -c Release --no-build --nologo --verbosity normal
```
