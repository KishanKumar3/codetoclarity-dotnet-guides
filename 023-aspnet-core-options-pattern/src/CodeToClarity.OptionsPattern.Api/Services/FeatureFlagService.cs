using CodeToClarity.OptionsPattern.Api.Options;
using Microsoft.Extensions.Options;

namespace CodeToClarity.OptionsPattern.Api.Services;

public sealed class FeatureFlagService : IDisposable
{
    private readonly IOptionsMonitor<FeatureFlagsOptions> _monitor;
    private readonly IDisposable? _changeSubscription;
    private int _reloadCount;

    public FeatureFlagService(IOptionsMonitor<FeatureFlagsOptions> monitor)
    {
        _monitor = monitor;
        _changeSubscription = _monitor.OnChange(_ => Interlocked.Increment(ref _reloadCount));
    }

    public bool IsNewFeatureEnabled() => _monitor.CurrentValue.EnableNewFeature;

    public FeatureFlagsOptions Current => _monitor.CurrentValue;

    public int ReloadCount => Volatile.Read(ref _reloadCount);

    public void Dispose() => _changeSubscription?.Dispose();
}
