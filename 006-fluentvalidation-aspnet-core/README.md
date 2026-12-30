# FluentValidation in ASP.NET Core

Runnable companion project for [How to Use FluentValidation in ASP.NET Core: Write Powerful and Clean Validations](https://www.codetoclarity.in/read/fluentvalidation-in-aspnet-core).

## Concept-to-Code Map

| Blog Section / Concept | Implementation |
| :--- | :--- |
| Data Annotations anti-pattern baseline | [`AnnotatedRegisterUserRequest.cs`](./src/CodeToClarity.FluentValidation.Api/Legacy/AnnotatedRegisterUserRequest.cs) |
| Clean, attribute-free request models | [`RegisterUserRequest.cs`](./src/CodeToClarity.FluentValidation.Api/Models/RegisterUserRequest.cs), [`AddressRequest.cs`](./src/CodeToClarity.FluentValidation.Api/Models/AddressRequest.cs) |
| `AbstractValidator<T>`, `Must()`, `CascadeMode.Stop`, `When`/`Unless`, `MustAsync()`, `SetValidator()` | [`RegisterUserValidator.cs`](./src/CodeToClarity.FluentValidation.Api/Validators/RegisterUserValidator.cs) |
| Nested object validator (`Address.*` errors) | [`AddressValidator.cs`](./src/CodeToClarity.FluentValidation.Api/Validators/AddressValidator.cs) |
| Async database uniqueness repository | [`ICodeToClarityUserRepository.cs`](./src/CodeToClarity.FluentValidation.Api/Repositories/ICodeToClarityUserRepository.cs), [`InMemoryCodeToClarityUserRepository.cs`](./src/CodeToClarity.FluentValidation.Api/Repositories/InMemoryCodeToClarityUserRepository.cs) |
| Assembly DI registration and Minimal API `ValidationProblem` endpoint | [`Program.cs`](./src/CodeToClarity.FluentValidation.Api/Program.cs) |
| Controller-based API validation | [`CodeToClarityController.cs`](./src/CodeToClarity.FluentValidation.Api/Controllers/CodeToClarityController.cs) |
| Live pipeline verification (`CascadeMode.Stop`, `MustAsync`, sync guard) | [`Program.cs`](./src/CodeToClarity.FluentValidation.Demo/Program.cs) |
| Isolated unit tests (`TestValidateAsync`) and HTTP endpoint tests | [`RegisterUserValidatorTests.cs`](./tests/CodeToClarity.FluentValidation.Tests/RegisterUserValidatorTests.cs), [`RegistrationEndpointTests.cs`](./tests/CodeToClarity.FluentValidation.Tests/RegistrationEndpointTests.cs) |

## Prerequisites

- .NET 10.0 SDK (the FluentValidation patterns also apply identically on .NET 8 and .NET 9)

## Quickstart

```bash
# Run unit and integration tests
dotnet test --nologo

# Run the live pipeline verification demo
dotnet run --project src/CodeToClarity.FluentValidation.Demo

# Start the API locally and send requests from requests.http
dotnet run --project src/CodeToClarity.FluentValidation.Api
```
