using CodeToClarity.OptionsPattern.Api.Options;
using Microsoft.Extensions.Options;

namespace CodeToClarity.OptionsPattern.Api.Services;

public sealed class CheckoutService
{
    private readonly PaymentGatewayOptions _stripeConfig;
    private readonly PaymentGatewayOptions _paypalConfig;

    public CheckoutService(IOptionsSnapshot<PaymentGatewayOptions> snapshot)
    {
        _stripeConfig = snapshot.Get(PaymentGatewayOptions.StripeName);
        _paypalConfig = snapshot.Get(PaymentGatewayOptions.PayPalName);
    }

    public GatewayTarget ResolveGateway(string provider)
    {
        var (canonicalName, config) = provider.Equals(PaymentGatewayOptions.StripeName, StringComparison.OrdinalIgnoreCase)
            ? (PaymentGatewayOptions.StripeName, _stripeConfig)
            : provider.Equals(PaymentGatewayOptions.PayPalName, StringComparison.OrdinalIgnoreCase)
                ? (PaymentGatewayOptions.PayPalName, _paypalConfig)
                : throw new ArgumentException($"Unsupported payment provider '{provider}'.", nameof(provider));

        return new GatewayTarget(canonicalName, config.ApiUrl, config.TimeoutSeconds);
    }
}

public sealed record GatewayTarget(string Provider, string ApiUrl, int TimeoutSeconds);
