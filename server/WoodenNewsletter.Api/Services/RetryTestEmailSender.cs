
using System.Collections.Concurrent;
using MailKit.Net.Smtp;

namespace WoodenNewsletter.Api.Services;

public sealed class RetryTestEmailSender : IEmailSender
{
    private readonly ILogger<RetryTestEmailSender> _logger;

    private readonly ConcurrentDictionary<string, int>
        _attempts = new(StringComparer.OrdinalIgnoreCase);

    public RetryTestEmailSender(
        ILogger<RetryTestEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(
        string recipient,
        string subject,
        string html,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var attempt = _attempts.AddOrUpdate(
            recipient,
            1,
            (_, previous) => previous + 1);

        if (attempt == 1)
        {
            _logger.LogWarning(
                "SIMULATED SMTP FAILURE for {Recipient}.",
                recipient);

            throw new SmtpCommandException(
                SmtpErrorCode.RecipientNotAccepted,
                SmtpStatusCode.MailboxBusy,
                "Simulated temporary SMTP failure (450).");
        }

        _logger.LogInformation(
            "SIMULATED RETRY SUCCESS for {Recipient}. Attempt: {Attempt}. Subject: {Subject}",
            recipient,
            attempt,
            subject);

        return Task.CompletedTask;
    }
}
