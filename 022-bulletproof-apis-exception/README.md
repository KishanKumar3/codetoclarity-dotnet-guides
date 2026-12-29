# Global Exception Handling in .NET 10

Runnable companion project for [Build Bulletproof APIs: Global Exception Handling in .NET 10](https://www.codetoclarity.in/read/bulletproof-apis-exception-handling-net10).

## Concept-to-Code Map

| Blog Section / Concept | Implementation |
| :--- | :--- |
| Legacy `ExceptionHandlingMiddleware` (`HasStarted` guard) | [`ExceptionHandlingMiddleware.cs`](./src/CodeToClarity.ExceptionHandling.Api/Legacy/ExceptionHandlingMiddleware.cs) |
| Custom domain exception hierarchy (`CodeToClarityException`) | [`Exceptions/`](./src/CodeToClarity.ExceptionHandling.Api/Exceptions) |
| `GlobalExceptionHandler` with safe error masking & `IProblemDetailsService` | [`GlobalExceptionHandler.cs`](./src/CodeToClarity.ExceptionHandling.Api/Handlers/GlobalExceptionHandler.cs) |
| Chained `ValidationExceptionHandler` (ordered DI registration) | [`ValidationExceptionHandler.cs`](./src/CodeToClarity.ExceptionHandling.Api/Handlers/ValidationExceptionHandler.cs) |
| .NET 10 `SuppressDiagnosticsCallback` & RFC 9457 `traceId` setup | [`Program.cs`](./src/CodeToClarity.ExceptionHandling.Api/Program.cs) |
| `Result<T>` pattern for expected failures without throwing | [`Result.cs`](./src/CodeToClarity.ExceptionHandling.Api/Common/Result.cs) |
| End-to-end integration tests (`IExceptionHandler` chain, log suppression, legacy middleware) | [`ExceptionHandlingPipelineTests.cs`](./tests/CodeToClarity.ExceptionHandling.Tests/ExceptionHandlingPipelineTests.cs) |
| `BenchmarkDotNet` comparison: throwing exceptions vs `Result<T>` | [`ExceptionVsResultBenchmarks.cs`](./src/CodeToClarity.ExceptionHandling.Benchmarks/ExceptionVsResultBenchmarks.cs) |

## Prerequisites

- .NET 10.0 SDK

## Quickstart

```bash
# Run all integration tests (RFC 9457 ProblemDetails, handler chaining, SuppressDiagnosticsCallback)
dotnet test --nologo

# Run the live IExceptionHandler + SuppressDiagnosticsCallback verification demo
dotnet run --project src/CodeToClarity.ExceptionHandling.Benchmarks -c Release -- --demo

# Run the BenchmarkDotNet comparison (Exceptions vs Result<T>)
dotnet run --project src/CodeToClarity.ExceptionHandling.Benchmarks -c Release -- --summary

# Start the API locally and test endpoints via requests.http
dotnet run --project src/CodeToClarity.ExceptionHandling.Api
```
