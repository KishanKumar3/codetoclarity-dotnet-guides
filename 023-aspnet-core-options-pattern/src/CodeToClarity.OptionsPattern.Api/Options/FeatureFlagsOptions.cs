using System.ComponentModel.DataAnnotations;

namespace CodeToClarity.OptionsPattern.Api.Options;

public sealed class FeatureFlagsOptions
{
    public const string SectionName = "FeatureFlags";

    [Required]
    public string Theme { get; set; } = "Default";

    public bool EnableNewFeature { get; set; }

    [Range(1, 10000)]
    public int RateLimitPerMinute { get; set; } = 60;
}
