using System.Text.Json;

namespace CodeToClarity.SecurityHeaders.Api;

public static class CspReportEndpoints
{
    public static void MapSecurityDemoEndpoints(this WebApplication app, SecurityMode mode)
    {
        app.MapGet("/health", () => Results.Ok(new
        {
            status = "ok",
            mode = mode.ToString(),
            environment = app.Environment.EnvironmentName
        }));

        app.MapGet("/api/orders", () => Results.Ok(new
        {
            account = "Checking-4821",
            balance = 4250.00m,
            currency = "USD"
        }));

        app.MapGet("/uploads/avatar.jpg", () =>
        {
            byte[] minimalJpegHeader = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
            return Results.Bytes(minimalJpegHeader, "image/jpeg");
        });

        app.MapPost("/csp-report", async (HttpRequest request, ILoggerFactory loggerFactory) =>
        {
            var logger = loggerFactory.CreateLogger("CspReport");
            using var reader = new StreamReader(request.Body);
            var rawPayload = await reader.ReadToEndAsync();

            if (!string.IsNullOrWhiteSpace(rawPayload))
            {
                try
                {
                    using var doc = JsonDocument.Parse(rawPayload);
                    logger.LogWarning("CSP violation reported: {Payload}", doc.RootElement.GetRawText());
                }
                catch (JsonException)
                {
                    logger.LogWarning("Malformed CSP violation payload received.");
                }
            }

            return Results.NoContent();
        });
    }
}
