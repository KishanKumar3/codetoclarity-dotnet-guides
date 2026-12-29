using System.Text.Json;

namespace CodeToClarity.ExceptionHandling.Api.Legacy;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Legacy middleware caught an unhandled exception.");

            // Attempting to alter headers or status codes after streaming begins throws InvalidOperationException.
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var payload = JsonSerializer.Serialize(new
            {
                status = StatusCodes.Status500InternalServerError,
                message = "Internal server error"
            });

            await context.Response.WriteAsync(payload);
        }
    }
}
