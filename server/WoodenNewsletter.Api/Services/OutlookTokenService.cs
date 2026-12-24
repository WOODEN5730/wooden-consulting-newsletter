
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;

namespace WoodenNewsletter.Api.Services;

public sealed class OutlookTokenService
{
    private readonly IConfidentialClientApplication _app;

    private static readonly string[] Scopes =
    {
        "https://outlook.office365.com/.default"
    };

    public OutlookTokenService(
        IOptions<EmailSettings> options)
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.ClientId))
            throw new InvalidOperationException(
                "EmailSettings:ClientId is missing.");

        if (string.IsNullOrWhiteSpace(settings.TenantId))
            throw new InvalidOperationException(
                "EmailSettings:TenantId is missing.");

        if (string.IsNullOrWhiteSpace(settings.ClientSecret))
            throw new InvalidOperationException(
                "EmailSettings:ClientSecret is missing. Configure it using User Secrets.");

        _app = ConfidentialClientApplicationBuilder
            .Create(settings.ClientId)
            .WithClientSecret(settings.ClientSecret)
            .WithAuthority(
                $"https://login.microsoftonline.com/{settings.TenantId}")
            .Build();
    }

    public async Task<string> GetAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await _app
            .AcquireTokenForClient(Scopes)
            .ExecuteAsync(cancellationToken);

        return result.AccessToken;
    }
}
