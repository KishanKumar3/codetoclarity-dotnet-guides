using CodeToClarity.OptionsPattern.Api.Options;
using Microsoft.Extensions.Options;

namespace CodeToClarity.OptionsPattern.Api.Services;

public sealed class EmailService
{
    private readonly EmailOptions _emailOptions;

    public EmailService(IOptions<EmailOptions> options)
    {
        _emailOptions = options.Value;
    }

    public EmailDispatchReceipt SendPreview(string to, string subject)
    {
        return new EmailDispatchReceipt(
            Sender: _emailOptions.SenderAddress,
            Recipient: to,
            Subject: subject,
            MaxRetries: _emailOptions.MaxRetries,
            HasApiKey: !string.IsNullOrWhiteSpace(_emailOptions.ApiKey));
    }
}

public sealed record EmailDispatchReceipt(
    string Sender,
    string Recipient,
    string Subject,
    int MaxRetries,
    bool HasApiKey);
