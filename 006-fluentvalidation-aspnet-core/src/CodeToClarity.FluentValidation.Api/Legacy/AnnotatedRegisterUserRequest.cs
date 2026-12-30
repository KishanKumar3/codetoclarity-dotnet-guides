using System.ComponentModel.DataAnnotations;

namespace CodeToClarity.FluentValidation.Api.Legacy;

public class AnnotatedRegisterUserRequest
{
    [Required]
    [MinLength(3)]
    public string? Username { get; set; }

    [Required]
    [EmailAddress]
    public string? Email { get; set; }

    [Required]
    [MinLength(8)]
    [RegularExpression(@"^(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one uppercase letter and one number.")]
    public string? Password { get; set; }

    [Compare("Password", ErrorMessage = "Passwords do not match.")]
    public string? ConfirmPassword { get; set; }
}
