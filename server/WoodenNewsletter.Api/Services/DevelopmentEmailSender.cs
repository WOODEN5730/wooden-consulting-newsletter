namespace WoodenNewsletter.Api.Services;

public sealed class DevelopmentEmailSender : IEmailSender
{
    private readonly ILogger<DevelopmentEmailSender> _logger;

    public DevelopmentEmailSender(
        ILogger<DevelopmentEmailSender> logger)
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

        _logger.LogInformation(
            "SIMULATED EMAIL to {Recipient}: {Subject}",
            recipient,
            subject);

        return Task.CompletedTask;
    }
}
