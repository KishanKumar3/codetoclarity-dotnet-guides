using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CodeToClarity.OptionsPattern.Api.Legacy;
using CodeToClarity.OptionsPattern.Api.Options;
using CodeToClarity.OptionsPattern.Api.Services;
using CodeToClarity.OptionsPattern.Api.Validation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CodeToClarity.OptionsPattern.Tests;

public class OptionsPatternTests
{
    [Fact]
    public void LegacyIConfiguration_FailsSilently_WhenSectionIsRenamedOrMissing()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Notifications:ApiKey"] = "SG.moved-key",
                ["Notifications:SenderAddress"] = "hello@codetoclarity.in",
                ["Notifications:MaxRetries"] = "4"
            })
            .Build();

        var legacy = new LegacyEmailService(config);
        var resolved = legacy.GetResolvedConfig();

        Assert.Null(resolved.ApiKey);
        Assert.Null(resolved.SenderAddress);
        Assert.Equal(1, resolved.MaxRetries);
    }

    [Fact]
    public void EmailService_CanBeUnitTestedDirectlyWithOptionsCreate()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new EmailOptions
        {
            ApiKey = "SG.unit_test_key_12345",
            SenderAddress = "test@codetoclarity.in",
            MaxRetries = 2
        });

        var service = new EmailService(options);
        var receipt = service.SendPreview("reader@codetoclarity.in", "Test Subject");

        Assert.Equal("test@codetoclarity.in", receipt.Sender);
        Assert.Equal(2, receipt.MaxRetries);
        Assert.True(receipt.HasApiKey);
    }

    [Fact]
    public async Task ValidateOnStart_ThrowsImmediately_WhenDataAnnotationsFail()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EmailSettings:ApiKey"] = "short",
            ["EmailSettings:SenderAddress"] = "invalid-email",
            ["EmailSettings:MaxRetries"] = "9"
        });

        builder.Services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        using var host = builder.Build();

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.Equal(3, ex.Failures.Count());
    }

    [Fact]
    public async Task CustomValidator_RejectsHighRetries_ForExternalDomains()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EmailSettings:ApiKey"] = "SG.valid_length_key_123",
            ["EmailSettings:SenderAddress"] = "alerts@external-vendor.com",
            ["EmailSettings:MaxRetries"] = "4"
        });

        builder.Services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();

        using var host = builder.Build();

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
        Assert.Contains("Only internal domains can use high retry limits.", ex.Failures);
    }

    [Fact]
    public async Task OptionsLifetimes_StaticSnapshotAndMonitor_BehaveAsDesignedOnReload()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"ctc-test-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(tempFile, JsonSerializer.Serialize(new
            {
                FeatureFlags = new { Theme = "VoidSlate", EnableNewFeature = false, RateLimitPerMinute = 60 }
            }));

            var builder = Host.CreateApplicationBuilder();
            builder.Configuration.Sources.Clear();
            builder.Configuration.AddJsonFile(tempFile, optional: false, reloadOnChange: true);

            builder.Services.AddOptions<FeatureFlagsOptions>()
                .BindConfiguration(FeatureFlagsOptions.SectionName);
            builder.Services.AddSingleton<FeatureFlagService>();

            using var host = builder.Build();
            await host.StartAsync();

            var monitorService = host.Services.GetRequiredService<FeatureFlagService>();
            var reloaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var _ = host.Services.GetRequiredService<IOptionsMonitor<FeatureFlagsOptions>>()
                .OnChange(_ => reloaded.TrySetResult());

            IOptions<FeatureFlagsOptions> staticInitial;
            using (var scope1 = host.Services.CreateScope())
            {
                staticInitial = scope1.ServiceProvider.GetRequiredService<IOptions<FeatureFlagsOptions>>();
                var snap1 = scope1.ServiceProvider.GetRequiredService<IOptionsSnapshot<FeatureFlagsOptions>>();
                Assert.False(staticInitial.Value.EnableNewFeature);
                Assert.False(snap1.Value.EnableNewFeature);
                Assert.False(monitorService.IsNewFeatureEnabled());
            }

            await File.WriteAllTextAsync(tempFile, JsonSerializer.Serialize(new
            {
                FeatureFlags = new { Theme = "Midnight", EnableNewFeature = true, RateLimitPerMinute = 120 }
            }));

            var completed = await Task.WhenAny(reloaded.Task, Task.Delay(TimeSpan.FromSeconds(2)));
            if (completed != reloaded.Task)
            {
                ((IConfigurationRoot)host.Services.GetRequiredService<IConfiguration>()).Reload();
            }

            using (var scope2 = host.Services.CreateScope())
            {
                var staticAfter = scope2.ServiceProvider.GetRequiredService<IOptions<FeatureFlagsOptions>>();
                var snapAfter = scope2.ServiceProvider.GetRequiredService<IOptionsSnapshot<FeatureFlagsOptions>>();

                // IOptions<T> stays pinned to its startup singleton snapshot.
                Assert.False(staticAfter.Value.EnableNewFeature);
                Assert.Equal("VoidSlate", staticAfter.Value.Theme);

                // IOptionsSnapshot<T> picks up updated config on the new scope.
                Assert.True(snapAfter.Value.EnableNewFeature);
                Assert.Equal("Midnight", snapAfter.Value.Theme);

                // IOptionsMonitor<T> updates immediately and invokes OnChange listeners.
                Assert.True(monitorService.IsNewFeatureEnabled());
                Assert.True(monitorService.ReloadCount >= 1);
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

    [Fact]
    public void CaptiveDependency_InjectingIOptionsSnapshotIntoSingleton_ThrowsWithScopeValidation()
    {
        var services = new ServiceCollection();
        services.AddOptions<FeatureFlagsOptions>();
        services.AddSingleton<BrokenSingletonConsumer>();

        // ValidateScopes + ValidateOnBuild mirrors ASP.NET Core Development host validation.
        var ex = Assert.Throws<AggregateException>(() => services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        }));

        Assert.Contains(
            ex.InnerExceptions,
            inner => inner is InvalidOperationException &&
                     inner.Message.Contains("Cannot consume scoped service", StringComparison.Ordinal));
    }

    [Fact]
    public void PostConfigure_AppliesFallbackSender_AndDevelopmentRetryOverride()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = Environments.Development
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EmailSettings:ApiKey"] = "SG.valid_length_key_123",
            ["EmailSettings:SenderAddress"] = "",
            ["EmailSettings:MaxRetries"] = "4"
        });

        builder.Services.AddOptions<EmailOptions>()
            .BindConfiguration(EmailOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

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

        using var host = builder.Build();
        var resolved = host.Services.GetRequiredService<IOptions<EmailOptions>>().Value;

        Assert.StartsWith("noreply@", resolved.SenderAddress);
        Assert.Equal(1, resolved.MaxRetries);
    }

    [Fact]
    public async Task ApiEndpoints_ServeValidatedOptionsAndNamedGateways()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Production));

        using var client = factory.CreateClient();

        var emailResponse = await client.GetFromJsonAsync<EmailDispatchReceipt>("/api/email/preview");
        Assert.NotNull(emailResponse);
        Assert.Equal("hello@codetoclarity.in", emailResponse.Sender);
        Assert.Equal(4, emailResponse.MaxRetries);

        var stripe = await client.GetFromJsonAsync<GatewayTarget>("/api/checkout/Stripe");
        var paypal = await client.GetFromJsonAsync<GatewayTarget>("/api/checkout/PayPal");
        Assert.Equal("https://api.stripe.com", stripe?.ApiUrl);
        Assert.Equal("https://api.paypal.com", paypal?.ApiUrl);

        var unsupported = await client.GetAsync("/api/checkout/Unknown");
        Assert.Equal(HttpStatusCode.BadRequest, unsupported.StatusCode);
    }

    private sealed class BrokenSingletonConsumer(IOptionsSnapshot<FeatureFlagsOptions> snapshot)
    {
        public FeatureFlagsOptions Snapshot => snapshot.Value;
    }
}
