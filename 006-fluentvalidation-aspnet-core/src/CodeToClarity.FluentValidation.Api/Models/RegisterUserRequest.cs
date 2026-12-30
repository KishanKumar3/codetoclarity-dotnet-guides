namespace CodeToClarity.FluentValidation.Api.Models;

public class RegisterUserRequest
{
    public string? Username { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
    public bool IsPremium { get; set; }
    public string? CompanyName { get; set; }
    public AddressRequest? Address { get; set; }
}
