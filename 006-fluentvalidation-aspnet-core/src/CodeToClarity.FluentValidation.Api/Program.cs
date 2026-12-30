using System.ComponentModel.DataAnnotations;
using CodeToClarity.FluentValidation.Api.Legacy;
using CodeToClarity.FluentValidation.Api.Models;
using CodeToClarity.FluentValidation.Api.Repositories;
using CodeToClarity.FluentValidation.Api.Validators;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<InMemoryCodeToClarityUserRepository>();
builder.Services.AddSingleton<ICodeToClarityUserRepository>(sp =>
    sp.GetRequiredService<InMemoryCodeToClarityUserRepository>());

// Scans the assembly and registers AbstractValidator<T> implementations with their DI dependencies.
// Manual alternative: builder.Services.AddScoped<IValidator<RegisterUserRequest>, RegisterUserValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterUserValidator>();

var app = builder.Build();

app.MapPost("/api/codetoclarity/register", async (
    RegisterUserRequest request,
    IValidator<RegisterUserRequest> validator,
    ICodeToClarityUserRepository userRepository,
    CancellationToken cancellationToken) =>
{
    var result = await validator.ValidateAsync(request, cancellationToken);

    if (!result.IsValid)
    {
        return Results.ValidationProblem(result.ToDictionary());
    }

    await userRepository.RegisterEmailAsync(request.Email!, cancellationToken);
    return Results.Ok(new { Message = "Registration successful." });
});

app.MapPost("/api/legacy/register", (AnnotatedRegisterUserRequest request) =>
{
    var context = new ValidationContext(request);
    var validationResults = new List<ValidationResult>();
    bool isValid = Validator.TryValidateObject(request, context, validationResults, validateAllProperties: true);

    if (!isValid)
    {
        var errors = validationResults
            .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : ["Model"])
                .Select(member => new { member, message = r.ErrorMessage ?? "Validation failed." }))
            .GroupBy(x => x.member)
            .ToDictionary(g => g.Key, g => g.Select(x => x.message).ToArray());

        return Results.ValidationProblem(errors);
    }

    return Results.Ok(new { Message = "Legacy registration successful." });
});

app.MapControllers();

app.Run();

public partial class Program;
