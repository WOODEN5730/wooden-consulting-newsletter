
using System.Linq;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace WoodenNewsletter.Api.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly OutlookTokenService _tokenService;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        IOptions<EmailSettings> options,
        OutlookTokenService tokenService,
        ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task SendAsync(
        string to,
        string subject,
        string htmlContent,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(htmlContent);

        if (string.IsNullOrWhiteSpace(_settings.Host) ||
            string.IsNullOrWhiteSpace(_settings.Username) ||
            string.IsNullOrWhiteSpace(_settings.FromEmail))
        {
            throw new InvalidOperationException(
                "SMTP configuration is incomplete.");
        }

        if (_settings.Port <= 0)
        {
            throw new InvalidOperationException(
                "SMTP port must be valid.");
        }

        var accessToken =
            await _tokenService.GetAccessTokenAsync(cancellationToken);

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            _settings.FromName,
            _settings.FromEmail));

        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;

        message.Body = new BodyBuilder
        {
            HtmlBody = htmlContent
        }.ToMessageBody();

        using var client = new SmtpClient();

        try
        {
            await client.ConnectAsync(
                _settings.Host,
                _settings.Port,
                SecureSocketOptions.StartTls,
                cancellationToken);

            var oauth2 = new SaslMechanismOAuth2(
                _settings.Username,
                accessToken);

            await client.AuthenticateAsync(
                oauth2,
                cancellationToken);

            await client.SendAsync(
                FormatOptions.Default,
                message,
                message.From.Mailboxes.First(),
                message.To.Mailboxes,
                cancellationToken);

            _logger.LogInformation(
                "SMTP email successfully sent to {Recipient}",
                to);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "SMTP email delivery failed for {Recipient}",
                to);

            throw;
        }
        finally
        {
            if (client.IsConnected)
            {
                try
                {
                    await client.DisconnectAsync(
                        true,
                        CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "SMTP disconnect encountered an error.");
                }
            }
        }
    }
}
