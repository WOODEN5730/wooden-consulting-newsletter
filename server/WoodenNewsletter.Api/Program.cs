
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WoodenNewsletter.Api.Data;
using WoodenNewsletter.Api.Events;
using WoodenNewsletter.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// --------------------------------------------------
// Database
// --------------------------------------------------

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection is not configured.");

builder.Services.AddDbContext<NewsletterDbContext>(options =>
    options.UseSqlServer(connectionString));

// --------------------------------------------------
// Controllers, Swagger, and Authorization
// --------------------------------------------------

builder.Services.AddControllers();
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// --------------------------------------------------
// Test Sender
// 
builder.Services.AddSingleton<RetryTestEmailSender>();

// --------------------------------------------------
// Newsletter services and events
// --------------------------------------------------

builder.Services.AddSingleton<DeliveryQueue>();

builder.Services.AddScoped<NewsletterService>();
builder.Services.AddScoped<SubscriberService>();

builder.Services.AddScoped<NewsletterPublishedHandler>();

builder.Services.AddScoped<
    INewsletterEventDispatcher,
    NewsletterEventDispatcher>();

// --------------------------------------------------
// Email configuration
// --------------------------------------------------

builder.Services
    .AddOptions<EmailSettings>()
    .Bind(builder.Configuration.GetSection("EmailSettings"))
    .Validate(
        settings =>
            settings.UseOAuth2 &&
            !string.IsNullOrWhiteSpace(settings.ClientId) &&
            !string.IsNullOrWhiteSpace(settings.TenantId) &&
            !string.IsNullOrWhiteSpace(settings.ClientSecret),
        "Microsoft Entra OAuth2 configuration is incomplete.")
    .Validate(
        settings =>
            !string.IsNullOrWhiteSpace(settings.Host) &&
            !string.IsNullOrWhiteSpace(settings.Username) &&
            !string.IsNullOrWhiteSpace(settings.FromEmail) &&
            settings.Port > 0,
        "SMTP configuration is incomplete.")
    .ValidateOnStart();

// --------------------------------------------------
// Microsoft Entra OAuth and SMTP services
// --------------------------------------------------

builder.Services.AddSingleton<OutlookTokenService>();

builder.Services.AddScoped<SmtpEmailSender>();
builder.Services.AddScoped<DevelopmentEmailSender>();

// Select email sender based on EnableSending.
builder.Services.AddScoped<IEmailSender>(serviceProvider =>
{
    var settings = serviceProvider
        .GetRequiredService<IOptions<EmailSettings>>()
        .Value;

    var configuration = serviceProvider
        .GetRequiredService<IConfiguration>();

    var environment = serviceProvider
        .GetRequiredService<IWebHostEnvironment>();

    var useAlwaysFailSender =
        environment.IsDevelopment() &&
        configuration.GetValue<bool>(
            "EmailSettings:UseAlwaysFailSender");

    var useRetryTestSender =
        environment.IsDevelopment() &&
        configuration.GetValue<bool>(
            "EmailSettings:UseRetryTestSender");

    if (useAlwaysFailSender)
    {
        return serviceProvider
            .GetRequiredService<AlwaysFailEmailSender>();
    }

    if (useRetryTestSender)
    {
        return serviceProvider
            .GetRequiredService<RetryTestEmailSender>();
    }

    return settings.EnableSending
        ? serviceProvider.GetRequiredService<SmtpEmailSender>()
        : serviceProvider.GetRequiredService<DevelopmentEmailSender>();
});

builder.Services.AddSingleton<AlwaysFailEmailSender>();

builder.Services.AddScoped<IEmailService, EmailService>();

// --------------------------------------------------
// Background delivery worker
// --------------------------------------------------

builder.Services.AddHostedService<DeliveryWorker>();

// --------------------------------------------------
// CORS - React frontend
// --------------------------------------------------

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactClient", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5173",
                "http://localhost:5000")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// --------------------------------------------------
// Build application
// --------------------------------------------------

var app = builder.Build();

// --------------------------------------------------
// Development-only endpoints
// --------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // --------------------------------------------------
    // Development email test
    // Uses the configured IEmailSender.
    // --------------------------------------------------

    app.MapPost("/api/email/test", async (
        HttpContext context,
        IEmailSender emailSender,
        ILogger<Program> logger,
        CancellationToken cancellationToken) =>
    {
        var remoteIp = context.Connection.RemoteIpAddress;

        if (remoteIp is null ||
            !System.Net.IPAddress.IsLoopback(remoteIp))
        {
            return Results.Forbid();
        }

        const string recipient =
            "MichaelWooden@WoodenConsulting131.onmicrosoft.com";

        try
        {
            await emailSender.SendAsync(
                recipient,
                "Wooden Consulting Newsletter Test",
                """
                <h2>Wooden Consulting</h2>
                <p>Your newsletter email service test was successful.</p>
                """,
                cancellationToken);

            return Results.Ok(new
            {
                Success = true,
                Message = "Email test completed.",
                Recipient = recipient
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Results.StatusCode(499);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Email test failed for {Recipient}",
                recipient);

            return Results.Problem(
                title: "Email test failed",
                detail: "Check the API logs for the underlying error.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    });

    // --------------------------------------------------
    // Microsoft Entra application token test
    // Does NOT send an email.
    // --------------------------------------------------

    app.MapGet("/api/email/token-test", async (
        HttpContext context,
        OutlookTokenService tokenService,
        ILogger<Program> logger,
        CancellationToken cancellationToken) =>
    {
        var remoteIp = context.Connection.RemoteIpAddress;

        if (remoteIp is null ||
            !System.Net.IPAddress.IsLoopback(remoteIp))
        {
            return Results.Forbid();
        }

        try
        {
            var accessToken =
                await tokenService.GetAccessTokenAsync(
                    cancellationToken);

            return Results.Ok(new
            {
                Success = !string.IsNullOrWhiteSpace(accessToken),
                Message =
                    "Microsoft Entra application token acquired successfully."
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Results.StatusCode(499);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Microsoft Entra token acquisition failed.");

            return Results.Problem(
                title: "Token acquisition failed",
                detail: "Check the API logs for the underlying error.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    });

    // --------------------------------------------------
    // Microsoft 365 SMTP test
    // Uses SmtpEmailSender directly.
    // Does NOT change DeliveryWorker configuration.
    // --------------------------------------------------

    app.MapPost("/api/email/smtp-test", async (
        HttpContext context,
        SmtpEmailSender smtpSender,
        ILogger<Program> logger,
        CancellationToken cancellationToken) =>
    {
        var remoteIp = context.Connection.RemoteIpAddress;

        if (remoteIp is null ||
            !System.Net.IPAddress.IsLoopback(remoteIp))
        {
            return Results.Forbid();
        }

        const string testRecipient =
            "MichaelWooden@WoodenConsulting131.onmicrosoft.com";

        try
        {
            await smtpSender.SendAsync(
                testRecipient,
                "Wooden Consulting SMTP Test",
                """
                <html>
                    <body>
                        <h2>SMTP Test Successful</h2>
                        <p>
                            Your Wooden Consulting Newsletter
                            application successfully submitted
                            a test email through Microsoft 365 SMTP.
                        </p>
                    </body>
                </html>
                """,
                cancellationToken);

            return Results.Ok(new
            {
                Success = true,
                Message = "SMTP test email submitted successfully.",
                Recipient = testRecipient
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Results.StatusCode(499);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Microsoft 365 SMTP test failed.");

            return Results.Problem(
                title: "SMTP test failed",
                detail: "Check the API console logs for the underlying error.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    });
}

// --------------------------------------------------
// HTTP pipeline
// --------------------------------------------------

app.UseHttpsRedirection();

app.UseCors("ReactClient");

app.UseAuthorization();

app.MapControllers();

app.Run();
