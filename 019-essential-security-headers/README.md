# Essential HTTP Security Headers in ASP.NET Core

Runnable companion project for [Essential Security Headers Every .NET Developer Should Implement](https://www.codetoclarity.in/read/essential-security-headers-dotnet-developer-guide).

## Concept-to-Code Map

| Blog Section / Concept | Implementation |
| :--- | :--- |
| Unprotected baseline (`Server`, `X-Powered-By`, missing headers) | [`SecurityHeadersPipeline.cs`](./src/CodeToClarity.SecurityHeaders.Api/SecurityHeadersPipeline.cs) |
| Custom middleware (`X-Frame-Options`, `nosniff`, CSP, `X-XSS-Protection: 0`, `Referrer-Policy`, `Permissions-Policy`, header stripping) | [`SecurityHeadersMiddleware.cs`](./src/CodeToClarity.SecurityHeaders.Api/SecurityHeadersMiddleware.cs) |
| Built-in HSTS (`AddHsts`, `UseHsts` gated on non-Development) & Kestrel `AddServerHeader = false` | [`Program.cs`](./src/CodeToClarity.SecurityHeaders.Api/Program.cs) |
| `Content-Security-Policy-Report-Only` rollout & `POST /csp-report` collector | [`CspReportEndpoints.cs`](./src/CodeToClarity.SecurityHeaders.Api/CspReportEndpoints.cs) |
| Fluent production policy via `NetEscapades.AspNetCore.SecurityHeaders` | [`SecurityHeadersPipeline.cs`](./src/CodeToClarity.SecurityHeaders.Api/SecurityHeadersPipeline.cs) |
| Side-by-side header audit & CSP report-only CLI demo | [`Program.cs`](./src/CodeToClarity.SecurityHeaders.Demo/Program.cs) |
| Integration test suite covering all 4 pipeline modes & HTTP vs HTTPS | [`SecurityHeadersTests.cs`](./tests/CodeToClarity.SecurityHeaders.Tests/SecurityHeadersTests.cs) |

## Prerequisites

- .NET 10.0 SDK

## Quickstart

```bash
# Run all integration tests
dotnet test --nologo

# Compare Unprotected vs Hardened (NetEscapades) HTTP response headers
dotnet run --project src/CodeToClarity.SecurityHeaders.Demo -- --audit

# Verify Content-Security-Policy-Report-Only and POST /csp-report
dotnet run --project src/CodeToClarity.SecurityHeaders.Demo -- --csp-report

# Run the API locally (switch SecurityHeaders:Mode in appsettings.json)
dotnet run --project src/CodeToClarity.SecurityHeaders.Api
```
