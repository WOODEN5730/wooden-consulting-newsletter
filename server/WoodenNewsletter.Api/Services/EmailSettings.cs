namespace WoodenNewsletter.Api.Services;

public sealed class EmailSettings
{
    // Disable real sending until testing is complete
    public bool EnableSending { get; set; } = false;

    // Microsoft Entra application
    public string ClientId { get; set; } = string.Empty;

    // Personal Microsoft account
    public string TenantId { get; set; } = "consumers";

    // Sender information
    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } = "Wooden Consulting";

    // Microsoft OAuth authentication
    public bool UseOAuth2 { get; set; } = true;
}