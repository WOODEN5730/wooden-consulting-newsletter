namespace WoodenNewsletter.Api.Services;

public interface IEmailSender
{
    Task SendAsync(
        string recipient,
        string subject,
        string html,
        CancellationToken ct);
}