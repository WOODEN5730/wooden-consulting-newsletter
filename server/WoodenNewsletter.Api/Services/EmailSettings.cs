
namespace WoodenNewsletter.Api.Services;

public sealed class EmailSettings
{
    // Email delivery
    public bool EnableSending { get; set; } = false;

    // Microsoft Entra application credentials
    public string ClientId { get; set; } = string.Empty;

    public string TenantId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    // Microsoft 365 mailbox
    public string Username { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } =
        "Wooden Consulting";

    // SMTP configuration
    public string Host { get; set; } =
        "smtp.office365.com";

    public int Port { get; set; } = 587;

    // Authentication
    public bool UseOAuth2 { get; set; } = true;
}
