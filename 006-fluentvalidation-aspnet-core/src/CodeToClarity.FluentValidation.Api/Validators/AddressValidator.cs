using CodeToClarity.FluentValidation.Api.Models;
using FluentValidation;

namespace CodeToClarity.FluentValidation.Api.Validators;

public class AddressValidator : AbstractValidator<AddressRequest>
{
    public AddressValidator()
    {
        RuleFor(x => x.Street).NotEmpty().WithMessage("Street is required.");
        RuleFor(x => x.City).NotEmpty().WithMessage("City is required.");
        RuleFor(x => x.PostalCode).NotEmpty().WithMessage("Postal code is required.");
    }
}
