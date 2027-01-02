# CodeToClarity .NET Guides

Runnable companion projects, integration tests, and benchmarks for [.NET guides on CodeToClarity](https://www.codetoclarity.in/category/net).

## Companion Labs Index

| Post ID | Guide | Folder | Key Stack |
| :--- | :--- | :--- | :--- |
| `006` | [How to Use FluentValidation in ASP.NET Core: Write Powerful and Clean Validations](https://www.codetoclarity.in/read/fluentvalidation-in-aspnet-core) | [`006-fluentvalidation-aspnet-core`](./006-fluentvalidation-aspnet-core) | .NET 10, `FluentValidation` 12, Minimal APIs, `MustAsync`, `CascadeMode.Stop`, xUnit |
| `019` | [Essential Security Headers Every .NET Developer Should Implement](https://www.codetoclarity.in/read/essential-security-headers-dotnet-developer-guide) | [`019-essential-security-headers`](./019-essential-security-headers) | .NET 10, Security Headers Middleware, HSTS, CSP, `NetEscapades.AspNetCore.SecurityHeaders`, xUnit |
| `022` | [Build Bulletproof APIs: Global Exception Handling in .NET 10](https://www.codetoclarity.in/read/bulletproof-apis-exception-handling-net10) | [`022-bulletproof-apis-exception`](./022-bulletproof-apis-exception) | .NET 10, `IExceptionHandler`, RFC 9457 `ProblemDetails`, `Result<T>`, BenchmarkDotNet, xUnit |
| `023` | [The ASP.NET Core Options Pattern: Stop Reading Config Like It's 2015](https://www.codetoclarity.in/read/aspnet-core-options-pattern-stop-reading-config-like-its-2015) | [`023-aspnet-core-options-pattern`](./023-aspnet-core-options-pattern) | .NET 10, `IOptions<T>`, `IOptionsSnapshot<T>`, `IOptionsMonitor<T>`, `ValidateOnStart`, `IValidateOptions<T>`, xUnit |
| `062` | [HybridCache in .NET 9: L1/L2 Caching & Stampede Protection Guide](https://www.codetoclarity.in/read/hybridcache-dotnet-9-complete-guide-l1-l2-caching-stampede-protection) | [`062-hybridcache-dotnet-9-l1`](./062-hybridcache-dotnet-9-l1) | .NET 9, HybridCache, Redis, BenchmarkDotNet, xUnit |
| `110` | [Unit Testing Fundamentals in .NET: xUnit, AAA & Mocking](https://www.codetoclarity.in/read/unit-testing-fundamentals-dotnet-xunit-mocking-beginners) | [`110-unit-testing-fundamentals-dotnet`](./110-unit-testing-fundamentals-dotnet) | .NET 9, xUnit, AAA, `[Theory]`, `NSubstitute`, `FakeTimeProvider` |

## Running Any Lab

1. Open the target subfolder (for example `cd 062-hybridcache-dotnet-9-l1`).
2. Follow that folder's `README.md` for prerequisites and `dotnet test` / `dotnet run` commands.
