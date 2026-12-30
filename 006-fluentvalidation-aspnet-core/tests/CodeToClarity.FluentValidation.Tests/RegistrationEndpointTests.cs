using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CodeToClarity.FluentValidation.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CodeToClarity.FluentValidation.Tests;

public class RegistrationEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RegistrationEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task MinimalApi_Returns_ValidationProblem_On_Invalid_Request()
    {
        var payload = new RegisterUserRequest
        {
            Username = "ab",
            Email = "not-an-email",
            Password = "123",
            ConfirmPassword = "456",
            IsPremium = true,
            CompanyName = "",
            Address = new AddressRequest { Street = "123 Main", City = "", PostalCode = "560001" }
        };

        var response = await _client.PostAsJsonAsync("/api/codetoclarity/register", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("Username", out _));
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("Password", out _));
        Assert.True(errors.TryGetProperty("ConfirmPassword", out _));
        Assert.True(errors.TryGetProperty("CompanyName", out _));
        Assert.True(errors.TryGetProperty("Address.City", out _));
    }

    [Fact]
    public async Task MinimalApi_Returns_Ok_And_Blocks_Subsequent_Duplicate_Email()
    {
        var uniqueEmail = $"minimal-{Guid.NewGuid():N}@codetoclarity.in";
        var payload = CreateValidRequest(uniqueEmail);

        var firstResponse = await _client.PostAsJsonAsync("/api/codetoclarity/register", payload);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateResponse = await _client.PostAsJsonAsync("/api/codetoclarity/register", payload);
        Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);
        var body = await duplicateResponse.Content.ReadAsStringAsync();
        Assert.Contains("This email address is already registered.", body);
    }

    [Fact]
    public async Task Controller_Returns_BadRequest_List_On_Invalid_Payload()
    {
        var payload = CreateValidRequest("existing@codetoclarity.in");

        var response = await _client.PostAsJsonAsync("/api/controllers/CodeToClarity/register", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
        var firstError = doc.RootElement[0];
        Assert.Equal("Email", firstError.GetProperty("propertyName").GetString());
        Assert.Equal("This email address is already registered.", firstError.GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task Controller_Returns_Ok_On_Valid_Payload()
    {
        var payload = CreateValidRequest($"mvc-{Guid.NewGuid():N}@codetoclarity.in");

        var response = await _client.PostAsJsonAsync("/api/controllers/CodeToClarity/register", payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Registration successful.", body);
    }

    [Fact]
    public async Task Legacy_Annotated_Endpoint_Validates_DataAnnotations()
    {
        var payload = new
        {
            Username = "ab",
            Email = "bad",
            Password = "weak",
            ConfirmPassword = "mismatch"
        };

        var response = await _client.PostAsJsonAsync("/api/legacy/register", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Password must contain at least one uppercase letter and one number.", body);
        Assert.Contains("Passwords do not match.", body);
    }

    private static RegisterUserRequest CreateValidRequest(string email) => new()
    {
        Username = "codetoclarity01",
        Email = email,
        Password = "SecurePassword1",
        ConfirmPassword = "SecurePassword1",
        IsPremium = false,
        CompanyName = null,
        Address = new AddressRequest
        {
            Street = "42 Clarity Way",
            City = "Bengaluru",
            PostalCode = "560001"
        }
    };
}
