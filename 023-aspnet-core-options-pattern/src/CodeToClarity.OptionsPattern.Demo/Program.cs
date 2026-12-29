using System.Text.Json;
using CodeToClarity.OptionsPattern.Api.Options;
using CodeToClarity.OptionsPattern.Api.Services;
using CodeToClarity.OptionsPattern.Api.Validation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

var mode = args.FirstOrDefault() ?? "--all";

switch (mode)
{
    case "--validate-fail":
        await RunValidationFailureDemoAsync();
        break;
    case "--reload-demo":
        await RunLiveReloadDemoAsync();
        break;
    default:
        await RunValidationFailureDemoAsync();
        Console.WriteLine();
        await RunLiveReloadDemoAsync();
        break;
}

static async Task RunValidationFailureDemoAsync()
{
    const string green = "\u001b[32m";
    const string red = "\u001b[31m";
    const string yellow = "\u001b[33m";
    const string cyan = "\u001b[36m";
    const string dim = "\u001b[2m";
    const string reset = "\u001b[0m";

    Console.WriteLine($"{cyan}=== ValidateOnStart() Fail-Fast Verification ==={reset}");
    Console.WriteLine($"{dim}Config input: ApiKey=\"short\", SenderAddress=\"ops@external.com\", MaxRetries=5{reset}");

    var builder = Host.CreateApplicationBuilder();
    builder.Logging.ClearProviders();
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["EmailSettings:ApiKey"] = "short",
        ["EmailSettings:SenderAddress"] = "ops@external.com",
        ["EmailSettings:MaxRetries"] = "5"
    });

    builder.Services.AddOptions<EmailOptions>()
        .BindConfiguration(EmailOptions.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();

    using var host = builder.Build();
    try
    {
        await host.StartAsync();
    }
    catch (OptionsValidationException ex)
    {
        Console.WriteLine($"{red}FAIL-FAST TRIGGERED:{reset} {ex.GetType().Name} for {yellow}{ex.OptionsType.Name}{reset}");
        foreach (var failure in ex.Failures)
        {
            Console.WriteLine($"  {red}x{reset} {failure}");
        }
        Console.WriteLine($"{green}Result:{reset} Host startup aborted before accepting HTTP traffic (0 requests served).");
    }
}

static async Task RunLiveReloadDemoAsync()
{
    const string green = "\u001b[32m";
    const string yellow = "\u001b[33m";
    const string cyan = "\u001b[36m";
    const string dim = "\u001b[2m";
    const string reset = "\u001b[0m";

    Console.WriteLine($"{cyan}=== IOptions vs IOptionsSnapshot vs IOptionsMonitor ==={reset}");

    var tempFile = Path.Combine(Path.GetTempPath(), $"ctc-options-{Guid.NewGuid():N}.json");
    try
    {
        await WriteConfigAsync(tempFile, theme: "VoidSlate", enableNewFeature: false, rateLimit: 60);

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddJsonFile(tempFile, optional: false, reloadOnChange: true);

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

        builder.Services.AddSingleton<FeatureFlagService>();
        builder.Services.AddScoped<CheckoutService>();

        using var host = builder.Build();
        await host.StartAsync();

        var monitorService = host.Services.GetRequiredService<FeatureFlagService>();
        var reloaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var _ = host.Services.GetRequiredService<IOptionsMonitor<FeatureFlagsOptions>>()
            .OnChange(_ => reloaded.TrySetResult());

        using (var scope1 = host.Services.CreateScope())
        {
            var staticOpts = scope1.ServiceProvider.GetRequiredService<IOptions<FeatureFlagsOptions>>().Value;
            var snapOpts = scope1.ServiceProvider.GetRequiredService<IOptionsSnapshot<FeatureFlagsOptions>>().Value;
            var checkout = scope1.ServiceProvider.GetRequiredService<CheckoutService>();

            Console.WriteLine($"{dim}[Request #1 - Initial appsettings.json]{reset}");
            Console.WriteLine($"  IOptions<T>         : Theme={staticOpts.Theme}, NewFeature={staticOpts.EnableNewFeature}, RateLimit={staticOpts.RateLimitPerMinute}");
            Console.WriteLine($"  IOptionsSnapshot<T> : Theme={snapOpts.Theme}, NewFeature={snapOpts.EnableNewFeature}, RateLimit={snapOpts.RateLimitPerMinute}");
            Console.WriteLine($"  IOptionsMonitor<T>  : Theme={monitorService.Current.Theme}, NewFeature={monitorService.Current.EnableNewFeature}, OnChangeCount={monitorService.ReloadCount}");
            Console.WriteLine($"  Named Options       : Stripe={checkout.ResolveGateway("Stripe").ApiUrl} | PayPal={checkout.ResolveGateway("PayPal").ApiUrl}");
        }

        await WriteConfigAsync(tempFile, theme: "Midnight", enableNewFeature: true, rateLimit: 120);
        var completed = await Task.WhenAny(reloaded.Task, Task.Delay(TimeSpan.FromSeconds(2)));
        if (completed != reloaded.Task)
        {
            ((IConfigurationRoot)host.Services.GetRequiredService<IConfiguration>()).Reload();
        }

        using (var scope2 = host.Services.CreateScope())
        {
            var staticOpts = scope2.ServiceProvider.GetRequiredService<IOptions<FeatureFlagsOptions>>().Value;
            var snapOpts = scope2.ServiceProvider.GetRequiredService<IOptionsSnapshot<FeatureFlagsOptions>>().Value;

            Console.WriteLine($"{yellow}[Request #2 - After live appsettings.json reload]{reset}");
            Console.WriteLine($"  IOptions<T>         : Theme={staticOpts.Theme}, NewFeature={staticOpts.EnableNewFeature}, RateLimit={staticOpts.RateLimitPerMinute} {dim}(cached singleton){reset}");
            Console.WriteLine($"  IOptionsSnapshot<T> : Theme={green}{snapOpts.Theme}{reset}, NewFeature={green}{snapOpts.EnableNewFeature}{reset}, RateLimit={green}{snapOpts.RateLimitPerMinute}{reset} {dim}(fresh scope){reset}");
            Console.WriteLine($"  IOptionsMonitor<T>  : Theme={green}{monitorService.Current.Theme}{reset}, NewFeature={green}{monitorService.Current.EnableNewFeature}{reset}, OnChangeCount={green}{monitorService.ReloadCount}{reset}");
        }

        await host.StopAsync();
    }
    finally
    {
        if (File.Exists(tempFile))
        {
            File.Delete(tempFile);
        }
    }
}

static Task WriteConfigAsync(string path, string theme, bool enableNewFeature, int rateLimit)
{
    var payload = new
    {
        FeatureFlags = new
        {
            Theme = theme,
            EnableNewFeature = enableNewFeature,
            RateLimitPerMinute = rateLimit
        },
        PaymentGateways = new
        {
            Stripe = new
            {
                ApiUrl = "https://api.stripe.com",
                ApiKey = "sk_test_codetoclarity_stripe_123",
                TimeoutSeconds = 10
            },
            PayPal = new
            {
                ApiUrl = "https://api.paypal.com",
                ApiKey = "pp_test_codetoclarity_paypal_abc",
                TimeoutSeconds = 15
            }
        }
    };

    var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
    return File.WriteAllTextAsync(path, json);
}
