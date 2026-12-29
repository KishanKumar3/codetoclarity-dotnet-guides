using System.ComponentModel.DataAnnotations;

namespace CodeToClarity.OptionsPattern.Api.Options;

public sealed class EmailOptions
{
    public const string SectionName = "EmailSettings";

    [Required(ErrorMessage = "The SendGrid API Key is absolutely required.")]
    [MinLength(10, ErrorMessage = "The API key must be at least 10 characters long.")]
    public string ApiKey { get; set; } = string.Empty;

    [Required]
    [EmailAddress(ErrorMessage = "The sender address must be a valid email format.")]
    public string SenderAddress { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Max retries must be between 1 and 5.")]
    public int MaxRetries { get; set; } = 3;
}
