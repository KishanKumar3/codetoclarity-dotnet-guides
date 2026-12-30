using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CodeToClarity.FluentValidation.Api.Models;
using CodeToClarity.FluentValidation.Api.Repositories;
using FluentValidation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CodeToClarity.FluentValidation.Demo;

internal static class DemoRunner
{
    public static async Task<int> Main()
    {
        const string green = "\u001b[32m";
        const string red = "\u001b[31m";
        const string yellow = "\u001b[33m";
        const string cyan = "\u001b[36m";
        const string reset = "\u001b[0m";

        using var factory = new WebApplicationFactory<global::Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseContentRoot(AppContext.BaseDirectory);
                builder.ConfigureLogging(logging => logging.ClearProviders());
            });
        using var client = factory.CreateClient();
        var repo = factory.Services.GetRequiredService<InMemoryCodeToClarityUserRepository>();

        Console.WriteLine($"{cyan}=== FluentValidation Pipeline Verification (.NET 10 Minimal API) ==={reset}");

        repo.ResetLookupCount();
        var emptyEmailRequest = CreateValidRequest();
        emptyEmailRequest.Email = "";
        emptyEmailRequest.Password = "short";
        emptyEmailRequest.ConfirmPassword = "short";

        var cascadeResp = await client.PostAsJsonAsync("/api/codetoclarity/register", emptyEmailRequest);
        var cascadeErrors = await ReadValidationErrorsAsync(cascadeResp);
        Console.WriteLine($"{yellow}[1] Empty Email + Short Password (CascadeMode.Stop){reset}");
        Console.WriteLine($"    Status: {(int)cascadeResp.StatusCode} {cascadeResp.StatusCode} | DB Lookups: {green}{repo.EmailLookupCount}{reset}");
        foreach (var (field, messages) in cascadeErrors)
        {
            Console.WriteLine($"    {red}x{reset} {field}: {string.Join(" | ", messages)}");
        }

        repo.ResetLookupCount();
        var multiFailureRequest = new RegisterUserRequest
        {
            Username = "kishan_dev!",
            Email = "existing@codetoclarity.in",
            Password = "SecurePassword123",
            ConfirmPassword = "SecurePassword123",
            IsPremium = true,
            CompanyName = null,
            Address = new AddressRequest
            {
                Street = "221B Baker St",
                City = "",
                PostalCode = "560001"
            }
        };

        var multiResp = await client.PostAsJsonAsync("/api/codetoclarity/register", multiFailureRequest);
        var multiErrors = await ReadValidationErrorsAsync(multiResp);
        Console.WriteLine($"{yellow}[2] Must + MustAsync + When + Nested SetValidator{reset}");
        Console.WriteLine($"    Status: {(int)multiResp.StatusCode} {multiResp.StatusCode} | DB Lookups: {cyan}{repo.EmailLookupCount}{reset}");
        foreach (var (field, messages) in multiErrors)
        {
            Console.WriteLine($"    {red}x{reset} {field}: {string.Join(" | ", messages)}");
        }

        using (var scope = factory.Services.CreateScope())
        {
            var validator = scope.ServiceProvider.GetRequiredService<IValidator<RegisterUserRequest>>();
            try
            {
                validator.Validate(CreateValidRequest());
            }
            catch (AsyncValidatorInvokedSynchronouslyException ex)
            {
                Console.WriteLine($"{yellow}[3] Calling Validate() with Async Rules{reset}");
                Console.WriteLine($"    {red}x{reset} {ex.GetType().Name}: must invoke ValidateAsync()");
            }
        }

        repo.ResetLookupCount();
        var validResp = await client.PostAsJsonAsync("/api/codetoclarity/register", CreateValidRequest());
        var okBody = await validResp.Content.ReadAsStringAsync();
        Console.WriteLine($"{yellow}[4] Valid Registration (ValidateAsync + DI){reset}");
        Console.WriteLine($"    Status: {green}{(int)validResp.StatusCode} {validResp.StatusCode}{reset} | DB Lookups: {repo.EmailLookupCount} | Body: {okBody}");

        bool passed = cascadeResp.StatusCode == HttpStatusCode.BadRequest
            && multiResp.StatusCode == HttpStatusCode.BadRequest
            && validResp.StatusCode == HttpStatusCode.OK;

        return passed ? 0 : 1;
    }

    private static RegisterUserRequest CreateValidRequest() => new()
    {
        Username = "kishan01",
        Email = "newuser@codetoclarity.in",
        Password = "SecurePassword123",
        ConfirmPassword = "SecurePassword123",
        IsPremium = true,
        CompanyName = "CodeToClarity",
        Address = new AddressRequest
        {
            Street = "100 Main St",
            City = "Bengaluru",
            PostalCode = "560001"
        }
    };

    private static async Task<Dictionary<string, string[]>> ReadValidationErrorsAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = new Dictionary<string, string[]>();
        if (doc.RootElement.TryGetProperty("errors", out var errorsElement))
        {
            foreach (var prop in errorsElement.EnumerateObject())
            {
                errors[prop.Name] = prop.Value.EnumerateArray().Select(e => e.GetString() ?? "").ToArray();
            }
        }
        return errors;
    }
}
