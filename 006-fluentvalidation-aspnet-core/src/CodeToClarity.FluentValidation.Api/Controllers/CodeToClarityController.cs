using CodeToClarity.FluentValidation.Api.Models;
using CodeToClarity.FluentValidation.Api.Repositories;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace CodeToClarity.FluentValidation.Api.Controllers;

[ApiController]
[Route("api/controllers/[controller]")]
public class CodeToClarityController : ControllerBase
{
    private readonly IValidator<RegisterUserRequest> _validator;
    private readonly ICodeToClarityUserRepository _userRepository;

    public CodeToClarityController(
        IValidator<RegisterUserRequest> validator,
        ICodeToClarityUserRepository userRepository)
    {
        _validator = validator;
        _userRepository = userRepository;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _validator.ValidateAsync(request, cancellationToken);

        if (!result.IsValid)
        {
            return BadRequest(result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
        }

        await _userRepository.RegisterEmailAsync(request.Email!, cancellationToken);
        return Ok("Registration successful.");
    }
}
