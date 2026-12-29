using CodeToClarity.OptionsPattern.Api.Options;
using Microsoft.Extensions.Options;

namespace CodeToClarity.OptionsPattern.Api.Validation;

public sealed class EmailOptionsValidator : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        if (options.MaxRetries > 3 &&
            !options.SenderAddress.EndsWith("@codetoclarity.in", StringComparison.OrdinalIgnoreCase))
        {
            return ValidateOptionsResult.Fail("Only internal domains can use high retry limits.");
        }

        return ValidateOptionsResult.Success;
    }
}
