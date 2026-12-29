using CodeToClarity.OptionsPattern.Api.Legacy;
using CodeToClarity.OptionsPattern.Api.Options;
using CodeToClarity.OptionsPattern.Api.Services;
using CodeToClarity.OptionsPattern.Api.Validation;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<EmailOptions>()
    .BindConfiguration(EmailOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();

// PostConfigure runs after configuration binding and before IValidateOptions evaluation.
builder.Services.PostConfigure<EmailOptions>(options =>
{
    if (string.IsNullOrWhiteSpace(options.SenderAddress))
    {
        options.SenderAddress = $"noreply@{Environment.MachineName.ToLowerInvariant()}.internal";
    }

    if (builder.Environment.IsDevelopment())
    {
        options.MaxRetries = 1;
    }
});

builder.Services.AddOptions<FeatureFlagsOptions>()
    .BindConfiguration(FeatureFlagsOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<PaymentGatewayOptions>(PaymentGatewayOptions.StripeName)
    .BindConfiguration($"{PaymentGatewayOptions.SectionPrefix}:{PaymentGatewayOptions.StripeName}")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<PaymentGatewayOptions>(PaymentGatewayOptions.PayPalName)
    .BindConfiguration($"{PaymentGatewayOptions.SectionPrefix}:{PaymentGatewayOptions.PayPalName}")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddTransient<LegacyEmailService>();
builder.Services.AddTransient<EmailService>();
builder.Services.AddSingleton<FeatureFlagService>();
builder.Services.AddScoped<CheckoutService>();

var app = builder.Build();

app.MapGet("/api/legacy/email", (LegacyEmailService legacy) =>
    Results.Ok(legacy.GetResolvedConfig()));

app.MapGet("/api/email/preview", (EmailService emailService, string? to, string? subject) =>
    Results.Ok(emailService.SendPreview(
        to ?? "reader@codetoclarity.in",
        subject ?? "Options Pattern Verification")));

app.MapGet("/api/features/compare", (
    IOptions<FeatureFlagsOptions> staticOptions,
    IOptionsSnapshot<FeatureFlagsOptions> snapshotOptions,
    FeatureFlagService monitorService) =>
{
    return Results.Ok(new
    {
        Static = staticOptions.Value,
        Snapshot = snapshotOptions.Value,
        Monitor = monitorService.Current,
        MonitorReloadCount = monitorService.ReloadCount
    });
});

app.MapGet("/api/checkout/{provider}", (string provider, CheckoutService checkout) =>
{
    try
    {
        return Results.Ok(checkout.ResolveGateway(provider));
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();

public partial class Program;
