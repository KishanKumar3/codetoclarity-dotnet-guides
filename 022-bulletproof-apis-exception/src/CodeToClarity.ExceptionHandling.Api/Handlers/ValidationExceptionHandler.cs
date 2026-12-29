using CodeToClarity.ExceptionHandling.Api.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CodeToClarity.ExceptionHandling.Api.Handlers;

public sealed class ValidationExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ValidationExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public ValidationExceptionHandler(
        ILogger<ValidationExceptionHandler> logger,
        IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not RequestValidationException validationException)
        {
            return false;
        }

        _logger.LogWarning(
            "Validation failed for {Method} {Path} with {FieldCount} invalid field(s).",
            httpContext.Request.Method,
            httpContext.Request.Path,
            validationException.Errors.Count);

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        var problemDetails = new HttpValidationProblemDetails(validationException.Errors)
        {
            Type = "https://datatracker.ietf.org/doc/html/rfc9457",
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Detail = validationException.Message,
            Instance = httpContext.Request.Path
        };

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }
}
