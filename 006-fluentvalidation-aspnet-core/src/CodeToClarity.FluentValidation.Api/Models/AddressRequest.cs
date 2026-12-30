namespace CodeToClarity.FluentValidation.Api.Models;

public class AddressRequest
{
    public string? Street { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
}
