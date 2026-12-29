# ASP.NET Core Options Pattern

Runnable companion project for [The ASP.NET Core Options Pattern: Stop Reading Config Like It's 2015](https://www.codetoclarity.in/read/aspnet-core-options-pattern-stop-reading-config-like-its-2015).

## Concept-to-Code Map

| Blog Section / Concept | Implementation |
| :--- | :--- |
| Raw `IConfiguration` anti-pattern (magic strings, silent `null`) | [`LegacyEmailService.cs`](./src/CodeToClarity.OptionsPattern.Api/Legacy/LegacyEmailService.cs) |
| Strongly typed POCO with `SectionName` and Data Annotations | [`EmailOptions.cs`](./src/CodeToClarity.OptionsPattern.Api/Options/EmailOptions.cs) |
| `IOptions<T>` service consumption and `Options.Create` unit testing | [`EmailService.cs`](./src/CodeToClarity.OptionsPattern.Api/Services/EmailService.cs) |
| `ValidateDataAnnotations().ValidateOnStart()` and `PostConfigure<T>` | [`Program.cs`](./src/CodeToClarity.OptionsPattern.Api/Program.cs) |
| Cross-property validation with `IValidateOptions<EmailOptions>` | [`EmailOptionsValidator.cs`](./src/CodeToClarity.OptionsPattern.Api/Validation/EmailOptionsValidator.cs) |
| `IOptionsMonitor<T>` singleton live reload and `OnChange` listener | [`FeatureFlagService.cs`](./src/CodeToClarity.OptionsPattern.Api/Services/FeatureFlagService.cs) |
| Named Options (`"Stripe"`, `"PayPal"`) via `IOptionsSnapshot<T>.Get(...)` | [`CheckoutService.cs`](./src/CodeToClarity.OptionsPattern.Api/Services/CheckoutService.cs) |
| Live fail-fast validation and configuration reload demo | [`Program.cs`](./src/CodeToClarity.OptionsPattern.Demo/Program.cs) |
| Integration and lifetime verification tests | [`OptionsPatternTests.cs`](./tests/CodeToClarity.OptionsPattern.Tests/OptionsPatternTests.cs) |

## Prerequisites

- .NET 10.0 SDK

## Quickstart

```bash
# Run all unit and integration tests
dotnet test --nologo

# Prove ValidateOnStart() catches invalid config before traffic arrives
dotnet run --project src/CodeToClarity.OptionsPattern.Demo -- --validate-fail

# Compare IOptions, IOptionsSnapshot, IOptionsMonitor, and Named Options on live reload
dotnet run --project src/CodeToClarity.OptionsPattern.Demo -- --reload-demo

# Start the API locally and test endpoints via requests.http
dotnet run --project src/CodeToClarity.OptionsPattern.Api
```
