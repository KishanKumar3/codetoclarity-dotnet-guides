namespace CodeToClarity.ExceptionHandling.Api.Models;

public sealed record UserDto(int Id, string Email, string FullName);

public sealed record RegisterUserRequest(string? Email, string? FullName);

public sealed record ProductDto(int Id, string Name, decimal Price);
