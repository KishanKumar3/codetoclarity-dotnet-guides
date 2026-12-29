using System.ComponentModel.DataAnnotations;

namespace CodeToClarity.OptionsPattern.Api.Options;

public sealed class PaymentGatewayOptions
{
    public const string SectionPrefix = "PaymentGateways";
    public const string StripeName = "Stripe";
    public const string PayPalName = "PayPal";

    [Required]
    [Url]
    public string ApiUrl { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string ApiKey { get; set; } = string.Empty;

    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 10;
}
