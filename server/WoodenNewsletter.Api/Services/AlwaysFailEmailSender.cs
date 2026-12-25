
using MailKit.Net.Smtp;

namespace WoodenNewsletter.Api.Services;

public sealed class AlwaysFailEmailSender : IEmailSender
{
    private readonly ILogger<AlwaysFailEmailSender> _logger;

    public AlwaysFailEmailSender(
        ILogger<AlwaysFailEmailSender> logger)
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

        _logger.LogWarning(
            "SIMULATED PERMANENT TEST FAILURE for {Recipient}: {Subject}",
            recipient,
            subject);

        throw new SmtpCommandException(
            SmtpErrorCode.RecipientNotAccepted,
            SmtpStatusCode.MailboxBusy,
            "Simulated temporary SMTP failure for maximum retry test (450).");
    }
}
