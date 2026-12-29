using CodeToClarity.SecurityHeaders.Api;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
});

var configuredMode = builder.Configuration["SecurityHeaders:Mode"];
var mode = Enum.TryParse<SecurityMode>(configuredMode, ignoreCase: true, out var parsed)
    ? parsed
    : SecurityMode.NetEscapades;

var enableHttpsRedirection = builder.Configuration.GetValue("SecurityHeaders:EnableHttpsRedirection", true);

SecurityHeadersPipeline.ConfigureServices(builder.Services, options =>
{
    options.CspReportOnly = mode == SecurityMode.ReportOnly;
});

var app = builder.Build();

SecurityHeadersPipeline.ConfigurePipeline(app, mode, enableHttpsRedirection);
app.MapSecurityDemoEndpoints(mode);

app.Run();

public partial class Program;
