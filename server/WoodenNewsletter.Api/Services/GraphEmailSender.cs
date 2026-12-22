using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace WoodenNewsletter.Api.Services;

public sealed class GraphEmailSender : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly OutlookTokenService _tokenService;
    private readonly ILogger<GraphEmailSender> _logger;

    public GraphEmailSender(
        HttpClient httpClient,
        OutlookTokenService tokenService,
        ILogger<GraphEmailSender> logger)
    {
        _httpClient = httpClient;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task SendAsync(
        string recipient,
        string subject,
        string html,
        CancellationToken ct)
    {
        // ==========================================
        // 1. VALIDATE INPUT
        // ==========================================

        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(html);

        ct.ThrowIfCancellationRequested();

        // ==========================================
        // 2. GET MICROSOFT GRAPH ACCESS TOKEN
        // ==========================================

        var accessToken =
            await _tokenService.GetAccessTokenAsync(ct);

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new InvalidOperationException(
                "Microsoft Graph access token is unavailable.");
        }

        // ==========================================
        // 3. CREATE MICROSOFT GRAPH REQUEST
        // ==========================================

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://graph.microsoft.com/v1.0/me/sendMail");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                accessToken);

        // ==========================================
        // 4. BUILD HTML EMAIL MESSAGE
        // ==========================================

        request.Content = JsonContent.Create(new
        {
            message = new
            {
                subject,

                body = new
                {
                    contentType = "HTML",
                    content = html
                },

                toRecipients = new[]
                {
                    new
                    {
                        emailAddress = new
                        {
                            address = recipient
                        }
                    }
                }
            },

            saveToSentItems = true
        });

        // ==========================================
        // 5. SUBMIT EMAIL TO MICROSOFT GRAPH
        // ==========================================

        _logger.LogInformation(
            "Submitting newsletter to Microsoft Graph for {Recipient}",
            recipient);

        using var response =
            await _httpClient.SendAsync(request, ct);

        // ==========================================
        // 6. HANDLE FAILED REQUEST
        // ==========================================

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Microsoft Graph email submission failed. HTTP Status: {StatusCode}",
                (int)response.StatusCode);

            throw new HttpRequestException(
                $"Microsoft Graph email submission failed. HTTP Status: {(int)response.StatusCode}",
                inner: null,
                statusCode: response.StatusCode);
        }

        // ==========================================
        // 7. VERIFY EXPECTED HTTP 202 RESPONSE
        // ==========================================

        if (response.StatusCode != HttpStatusCode.Accepted)
        {
            _logger.LogError(
                "Unexpected Microsoft Graph response: {StatusCode}",
                response.StatusCode);

            throw new HttpRequestException(
                $"Unexpected Microsoft Graph response: {(int)response.StatusCode}",
                inner: null,
                statusCode: response.StatusCode);
        }

        // ==========================================
        // 8. LOG SUCCESSFUL SUBMISSION
        // ==========================================

        _logger.LogInformation(
            "Newsletter accepted by Microsoft Graph. Recipient: {Recipient}. Status: {StatusCode}",
            recipient,
            response.StatusCode);
    }
}