using CodeToClarity.FluentValidation.Api.Models;
using CodeToClarity.FluentValidation.Api.Repositories;
using FluentValidation;

namespace CodeToClarity.FluentValidation.Api.Validators;

public class RegisterUserValidator : AbstractValidator<RegisterUserRequest>
{
    public RegisterUserValidator(ICodeToClarityUserRepository userRepository)
    {
        RuleFor(x => x.Username)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Username is required.")
            .MinimumLength(3).WithMessage("Username must be at least 3 characters.")
            .MaximumLength(30).WithMessage("Username cannot exceed 30 characters.")
            .Must(IsAlphanumeric).WithMessage("Username can only contain letters and numbers.");

        // CascadeMode.Stop prevents EmailAddress and MustAsync DB queries from running on empty/malformed input.
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Please enter a valid email address.")
            .MustAsync(async (email, cancellationToken) =>
            {
                bool exists = await userRepository.EmailExistsAsync(email!, cancellationToken);
                return !exists;
            })
            .WithMessage("This email address is already registered.");

        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Passwords do not match.");

        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required for premium accounts.")
            .When(x => x.IsPremium);

        RuleFor(x => x.CompanyName)
            .Empty().WithMessage("Company name is only allowed for premium accounts.")
            .Unless(x => x.IsPremium);

        RuleFor(x => x.Address)
            .NotNull().WithMessage("Address is required.")
            .SetValidator(new AddressValidator()!);
    }

    private static bool IsAlphanumeric(string? value) =>
        value != null && value.All(char.IsLetterOrDigit);
}
