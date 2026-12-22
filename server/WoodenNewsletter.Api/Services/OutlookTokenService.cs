using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;

namespace WoodenNewsletter.Api.Services;

public sealed class OutlookTokenService
{
    private readonly IPublicClientApplication _app;
    private readonly EmailSettings _settings;

    private readonly SemaphoreSlim _lock = new(1, 1);

    private static readonly string[] Scopes =
    {
        "Mail.Send"
    };

    public OutlookTokenService(
        IConfiguration configuration,
        IOptions<EmailSettings> options)
    {
        _settings = options.Value;

        string clientId =
            configuration["AzureAd:ClientId"]
            ?? throw new InvalidOperationException(
                "AzureAd:ClientId is not configured.");

        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException(
                "Microsoft ClientId cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(_settings.FromEmail))
        {
            throw new InvalidOperationException(
                "EmailSettings:FromEmail is not configured.");
        }

        _app = PublicClientApplicationBuilder
            .Create(clientId)
            .WithAuthority(
                AzureCloudInstance.AzurePublic,
                AadAuthorityAudience.PersonalMicrosoftAccount)
            .WithDefaultRedirectUri()
            .Build();
    }

    // Initial interactive Microsoft sign-in
    public async Task<string> SignInAsync(
        CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);

        try
        {
            var result = await _app
                .AcquireTokenInteractive(Scopes)
                .ExecuteAsync(ct);

            if (!string.Equals(
                result.Account.Username,
                _settings.FromEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "The authenticated Microsoft account " +
                    "does not match EmailSettings:FromEmail.");
            }

            return result.Account.Username;
        }
        finally
        {
            _lock.Release();
        }
    }

    // Silent token acquisition for email delivery
    public async Task<string> GetAccessTokenAsync(
        CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);

        try
        {
            var accounts = await _app.GetAccountsAsync();

            var account = accounts.FirstOrDefault(a =>
                string.Equals(
                    a.Username,
                    _settings.FromEmail,
                    StringComparison.OrdinalIgnoreCase));

            if (account is null)
            {
                throw new InvalidOperationException(
                    "No authenticated Microsoft account found. " +
                    "Complete Microsoft sign-in first.");
            }

            try
            {
                var result = await _app
                    .AcquireTokenSilent(Scopes, account)
                    .ExecuteAsync(ct);

                return result.AccessToken;
            }
            catch (MsalUiRequiredException ex)
            {
                throw new InvalidOperationException(
                    "Microsoft authentication requires renewal. " +
                    "Interactive sign-in is required.",
                    ex);
            }
        }
        finally
        {
            _lock.Release();
        }
    }
}