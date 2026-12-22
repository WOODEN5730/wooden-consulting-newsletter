namespace WoodenNewsletter.Api.Services;

public interface IEmailService
{
    Task SendEmailAsync(
        string to,
        string subject,
        string htmlContent,
        CancellationToken cancellationToken = default);
}