using NetEscapades.AspNetCore.SecurityHeaders;

namespace CodeToClarity.SecurityHeaders.Api;

public enum SecurityMode
{
    Unprotected,
    CustomMiddleware,
    ReportOnly,
    NetEscapades
}

public static class SecurityHeadersPipeline
{
    public static void ConfigureServices(IServiceCollection services, Action<SecurityHeadersOptions>? configureCustom = null)
    {
        services.AddHsts(options =>
        {
            options.Preload = true;
            options.IncludeSubDomains = true;
            options.MaxAge = TimeSpan.FromDays(365);
        });

        services.Configure<SecurityHeadersOptions>(options => configureCustom?.Invoke(options));
    }

    public static HeaderPolicyCollection BuildNetEscapadesPolicy(bool reportOnly = false)
    {
        var policy = new HeaderPolicyCollection()
            .AddFrameOptionsDeny()
            .AddContentTypeOptionsNoSniff()
            .AddReferrerPolicyStrictOriginWhenCrossOrigin()
            .AddXssProtectionDisabled()
            .RemoveServerHeader()
            .AddStrictTransportSecurityMaxAgeIncludeSubDomains(maxAgeInSeconds: 31536000)
            .AddPermissionsPolicy(builder =>
            {
                builder.AddCamera().None();
                builder.AddMicrophone().None();
                builder.AddGeolocation().None();
            });

        void ConfigureCsp(CspBuilder builder)
        {
            builder.AddDefaultSrc().Self();
            builder.AddScriptSrc().Self().From("https://cdn.jsdelivr.net");
            builder.AddStyleSrc().Self().UnsafeInline();
            builder.AddImgSrc().Self().Data().OverHttps();
            builder.AddFontSrc().Self();
            builder.AddReportUri().To("/csp-report");
        }

        if (reportOnly)
        {
            policy.AddContentSecurityPolicyReportOnly(ConfigureCsp);
        }
        else
        {
            policy.AddContentSecurityPolicy(ConfigureCsp);
        }

        return policy;
    }

    public static void ConfigurePipeline(WebApplication app, SecurityMode mode, bool enableHttpsRedirection = false)
    {
        if (mode == SecurityMode.Unprotected)
        {
            // Simulate default server fingerprint headers exposed by unhardened hosts.
            app.Use(async (context, next) =>
            {
                context.Response.OnStarting(() =>
                {
                    context.Response.Headers["Server"] = "Kestrel";
                    context.Response.Headers["X-Powered-By"] = "ASP.NET";
                    return Task.CompletedTask;
                });
                await next();
            });
            return;
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        if (enableHttpsRedirection)
        {
            app.UseHttpsRedirection();
        }

        if (mode is SecurityMode.CustomMiddleware or SecurityMode.ReportOnly)
        {
            // Simulate a framework-injected X-Powered-By header before our middleware strips it.
            app.Use(async (context, next) =>
            {
                context.Response.Headers["X-Powered-By"] = "ASP.NET";
                await next();
            });
            app.UseMiddleware<SecurityHeadersMiddleware>();
            return;
        }

        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.Remove("X-Powered-By");
                return Task.CompletedTask;
            });
            await next();
        });
        app.UseSecurityHeaders(BuildNetEscapadesPolicy());
    }
}
