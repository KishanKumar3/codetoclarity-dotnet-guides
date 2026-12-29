using System.Diagnostics;
using CodeToClarity.ExceptionHandling.Api.Exceptions;
using CodeToClarity.ExceptionHandling.Api.Handlers;
using CodeToClarity.ExceptionHandling.Api.Models;
using CodeToClarity.ExceptionHandling.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    };
});

// Registration order defines the IExceptionHandler execution chain: specific handlers first, catch-all last.
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddSingleton<CodeToClarityCatalogService>();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    SuppressDiagnosticsCallback = context =>
    {
        // Suppress duplicate framework Error logs for expected domain exceptions handled by IExceptionHandler.
        if (context.Exception is CodeToClarityException)
        {
            return true;
        }

        // Preserve framework diagnostic logging for unexpected system failures.
        return false;
    }
});

app.MapGet("/api/users/{id:int}", async (int id, CodeToClarityCatalogService service) =>
{
    var user = await service.GetUserAsync(id);
    return Results.Ok(user);
});

app.MapPost("/api/users/register", async (RegisterUserRequest request, CodeToClarityCatalogService service) =>
{
    var created = await service.RegisterUserAsync(request);
    return Results.Created($"/api/users/{created.Id}", created);
});

app.MapGet("/api/auth/admin", () =>
{
    throw new UnauthorizedAccessException("Missing Administrator role claim.");
});

app.MapGet("/api/orders/crash", () =>
{
    throw new InvalidOperationException("Connection failed for sa@prod-sql-01; password=secret.");
});

app.MapGet("/api/products/{id:int}", async (int id, CodeToClarityCatalogService service) =>
{
    var result = await service.GetProductAsync(id);

    if (!result.IsSuccess)
    {
        return Results.NotFound(new { error = result.ErrorMessage });
    }

    return Results.Ok(result.Value);
});

app.Run();

public partial class Program;

namespace CodeToClarity.ExceptionHandling.Api
{
    public sealed class ApiMarker;
}
