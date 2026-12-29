using CodeToClarity.ExceptionHandling.Api.Common;
using CodeToClarity.ExceptionHandling.Api.Exceptions;
using CodeToClarity.ExceptionHandling.Api.Models;

namespace CodeToClarity.ExceptionHandling.Api.Services;

public sealed class CodeToClarityCatalogService
{
    private static readonly Dictionary<int, UserDto> Users = new()
    {
        [1] = new UserDto(1, "kishan@codetoclarity.in", "Kishan Kumar"),
        [2] = new UserDto(2, "reader@codetoclarity.in", "Alex Rivera")
    };

    private static readonly Dictionary<int, ProductDto> Products = new()
    {
        [1] = new ProductDto(1, "CodeToClarity Mechanical Keyboard", 149.00m),
        [2] = new ProductDto(2, ".NET 10 Architecture Handbook", 49.00m)
    };

    public ValueTask<UserDto> GetUserAsync(int id)
    {
        if (!Users.TryGetValue(id, out var user))
        {
            throw new ResourceNotFoundException("User", id);
        }

        return ValueTask.FromResult(user);
    }

    public ValueTask<UserDto> RegisterUserAsync(RegisterUserRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length < 2)
        {
            errors["fullName"] = ["Full name must be at least 2 characters."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }

        var normalizedEmail = request.Email!.Trim();
        if (Users.Values.Any(u => string.Equals(u.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DuplicateEmailException();
        }

        var created = new UserDto(Users.Count + 1, normalizedEmail, request.FullName!.Trim());
        return ValueTask.FromResult(created);
    }

    public ValueTask<Result<ProductDto>> GetProductAsync(int id)
    {
        if (!Products.TryGetValue(id, out var product))
        {
            return ValueTask.FromResult(Result<ProductDto>.Failure($"Product {id} was not found."));
        }

        return ValueTask.FromResult(Result<ProductDto>.Success(product));
    }
}
