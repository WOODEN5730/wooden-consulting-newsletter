namespace WoodenNewsletter.Api.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IEmailService _emailService;

    public SmtpEmailSender(IEmailService emailService)
    {
        _emailService = emailService;
    }

    public async Task SendAsync(
        string recipient,
        string subject,
        string html,
        CancellationToken ct)
    {
        await _emailService.SendEmailAsync(
            recipient,
            subject,
            html,
            ct);
    }
}