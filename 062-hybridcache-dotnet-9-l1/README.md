# HybridCache in .NET 9: L1/L2 Caching & Stampede Protection

Runnable companion project for [HybridCache in .NET 9: L1/L2 Caching & Stampede Protection Guide](https://www.codetoclarity.in/read/hybridcache-dotnet-9-complete-guide-l1-l2-caching-stampede-protection).

## Concept-to-Code Map

| Blog Section / Concept | Implementation |
| :--- | :--- |
| DI Registration, `MaximumPayloadBytes`, L1/L2 TTLs | [`Program.cs`](./src/CodeToClarity.HybridCache.Api/Program.cs) |
| `GetOrCreateAsync`, Tags & Linked `CancellationToken` | [`CodeToClarityCatalogService.cs`](./src/CodeToClarity.HybridCache.Api/Services/CodeToClarityCatalogService.cs) |
| `RemoveAsync` & `RemoveByTagAsync` Endpoints | [`CodeToClarityProductAdminController.cs`](./src/CodeToClarity.HybridCache.Api/Controllers/CodeToClarityProductAdminController.cs) |
| Native AOT `IHybridCacheSerializer<T>` (`IBufferWriter<byte>`) | [`CodeToClarityJsonCacheSerializer.cs`](./src/CodeToClarity.HybridCache.Api/Serialization/CodeToClarityJsonCacheSerializer.cs) |
| 500-Caller Stampede, Fault Resiliency & Redis L2 Sharing Tests | [`HybridCacheBehaviorTests.cs`](./tests/CodeToClarity.HybridCache.Tests/HybridCacheBehaviorTests.cs) |
| `IMemoryCache` vs `IDistributedCache` vs `HybridCache` Benchmarks | [`CachingBenchmarks.cs`](./src/CodeToClarity.HybridCache.Benchmarks/CachingBenchmarks.cs) |

## Prerequisites

- .NET 9.0 SDK
- Docker (optional, for live Redis L2 distributed cache)

## Quickstart

```bash
# Start Redis L2 (optional; tests fall back cleanly if Redis is offline)
docker compose up -d --wait

# Run all unit & Redis L2 integration tests
dotnet test --nologo

# Run the 500-caller stampede comparison demo
dotnet run --project src/CodeToClarity.HybridCache.Benchmarks -c Release -- --demo

# Run BenchmarkDotNet suite (short job)
dotnet run --project src/CodeToClarity.HybridCache.Benchmarks -c Release -- --filter "*" --job short
```
