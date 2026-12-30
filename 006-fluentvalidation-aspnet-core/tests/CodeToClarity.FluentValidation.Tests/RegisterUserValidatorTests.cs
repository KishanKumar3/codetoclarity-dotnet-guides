using CodeToClarity.FluentValidation.Api.Models;
using CodeToClarity.FluentValidation.Api.Repositories;
using CodeToClarity.FluentValidation.Api.Validators;
using FluentValidation;
using FluentValidation.TestHelper;

namespace CodeToClarity.FluentValidation.Tests;

public class RegisterUserValidatorTests
{
    private readonly InMemoryCodeToClarityUserRepository _repository = new();
    private readonly RegisterUserValidator _validator;

    public RegisterUserValidatorTests()
    {
        _validator = new RegisterUserValidator(_repository);
    }

    [Fact]
    public async Task Should_Pass_When_All_Fields_Are_Valid()
    {
        var request = CreateValidRequest();

        var result = await _validator.TestValidateAsync(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Should_Fail_When_Username_Contains_NonAlphanumeric_Characters()
    {
        var request = CreateValidRequest();
        request.Username = "code_user!";

        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Username)
            .WithErrorMessage("Username can only contain letters and numbers.");
    }

    [Fact]
    public async Task Should_Stop_Cascade_And_Skip_Db_Lookup_When_Email_Is_Empty()
    {
        _repository.ResetLookupCount();
        var request = CreateValidRequest();
        request.Email = string.Empty;

        var result = await _validator.ValidateAsync(request);

        Assert.False(result.IsValid);
        var emailErrors = result.Errors.Where(e => e.PropertyName == nameof(RegisterUserRequest.Email)).ToList();
        Assert.Single(emailErrors);
        Assert.Equal("Email is required.", emailErrors[0].ErrorMessage);
        Assert.Equal(0, _repository.EmailLookupCount);
    }

    [Fact]
    public async Task Should_Skip_Db_Lookup_When_Email_Format_Is_Invalid()
    {
        _repository.ResetLookupCount();
        var request = CreateValidRequest();
        request.Email = "not-an-email";

        var result = await _validator.ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserRequest.Email));
        Assert.Equal(0, _repository.EmailLookupCount);
    }

    [Fact]
    public async Task Should_Fail_When_Email_Already_Exists_In_Repository()
    {
        _repository.ResetLookupCount();
        var request = CreateValidRequest();
        request.Email = "existing@codetoclarity.in";

        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Email)
            .WithErrorMessage("This email address is already registered.");
        Assert.Equal(1, _repository.EmailLookupCount);
    }

    [Fact]
    public async Task Should_Fail_When_Passwords_Do_Not_Match()
    {
        var request = CreateValidRequest();
        request.ConfirmPassword = "DifferentPassword1";

        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword)
            .WithErrorMessage("Passwords do not match.");
    }

    [Fact]
    public async Task Should_Require_CompanyName_Only_When_IsPremium_Is_True()
    {
        var premiumWithoutCompany = CreateValidRequest();
        premiumWithoutCompany.IsPremium = true;
        premiumWithoutCompany.CompanyName = "";

        var premiumResult = await _validator.TestValidateAsync(premiumWithoutCompany);
        premiumResult.ShouldHaveValidationErrorFor(x => x.CompanyName)
            .WithErrorMessage("Company name is required for premium accounts.");

        var freeWithCompany = CreateValidRequest();
        freeWithCompany.IsPremium = false;
        freeWithCompany.CompanyName = "Acme Corp";

        var freeResult = await _validator.TestValidateAsync(freeWithCompany);
        freeResult.ShouldHaveValidationErrorFor(x => x.CompanyName)
            .WithErrorMessage("Company name is only allowed for premium accounts.");
    }

    [Fact]
    public async Task Should_Report_Dotted_Property_Name_For_Nested_Address_Errors()
    {
        var request = CreateValidRequest();
        request.Address!.City = "";

        var result = await _validator.ValidateAsync(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Address.City" && e.ErrorMessage == "City is required.");
    }

    [Fact]
    public async Task Should_Fail_When_Address_Is_Null()
    {
        var request = CreateValidRequest();
        request.Address = null;

        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Address)
            .WithErrorMessage("Address is required.");
    }

    [Fact]
    public void Should_Throw_When_Synchronous_Validate_Is_Called_With_Async_Rules()
    {
        var request = CreateValidRequest();

        Assert.Throws<AsyncValidatorInvokedSynchronouslyException>(() => _validator.Validate(request));
    }

    private static RegisterUserRequest CreateValidRequest() => new()
    {
        Username = "codeuser01",
        Email = "user@codetoclarity.in",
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
