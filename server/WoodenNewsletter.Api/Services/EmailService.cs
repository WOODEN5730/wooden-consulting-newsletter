namespace WoodenNewsletter.Api.Services;

public sealed class EmailService : IEmailService
{
    private readonly IEmailSender _emailSender;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IEmailSender emailSender,
        ILogger<EmailService> logger)
    {
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task SendEmailAsync(
        string to,
        string subject,
        string htmlContent,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(htmlContent);

        try
        {
            _logger.LogInformation(
                "Preparing newsletter email for {Recipient}",
                to);

            await _emailSender.SendAsync(
                to,
                subject,
                htmlContent,
                cancellationToken);

            _logger.LogInformation(
                "Newsletter email submitted for {Recipient}",
                to);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Newsletter email delivery failed for {Recipient}",
                to);

            throw;
        }
    }
}