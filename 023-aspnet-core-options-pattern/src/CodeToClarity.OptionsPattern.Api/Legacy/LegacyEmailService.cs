namespace CodeToClarity.OptionsPattern.Api.Legacy;

public sealed class LegacyEmailService
{
    private readonly string? _apiKey;
    private readonly string? _senderAddress;
    private readonly int _maxRetries;

    public LegacyEmailService(IConfiguration configuration)
    {
        _apiKey = configuration["EmailSettings:ApiKey"];
        _senderAddress = configuration["EmailSettings:SenderAddress"];

        if (!int.TryParse(configuration["EmailSettings:MaxRetries"], out _maxRetries))
        {
            _maxRetries = 1;
        }
    }

    public LegacyEmailConfigSnapshot GetResolvedConfig() =>
        new(_apiKey, _senderAddress, _maxRetries);
}

public sealed record LegacyEmailConfigSnapshot(
    string? ApiKey,
    string? SenderAddress,
    int MaxRetries);
