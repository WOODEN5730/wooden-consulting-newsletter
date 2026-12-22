using Microsoft.EntityFrameworkCore;
using System.Net;

using WoodenNewsletter.Api.Data;
using WoodenNewsletter.Api.Events;
using WoodenNewsletter.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. DATABASE CONFIGURATION
// ==========================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection is not configured.");

builder.Services.AddDbContext<NewsletterDbContext>(options =>
    options.UseSqlServer(connectionString));

// ==========================================
// 2. CONTROLLERS AND SWAGGER
// ==========================================

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

// ==========================================
// 3. NEWSLETTER SERVICES
// ==========================================

builder.Services.AddSingleton<DeliveryQueue>();

builder.Services.AddScoped<NewsletterService>();

builder.Services.AddScoped<SubscriberService>();

builder.Services.AddScoped<NewsletterPublishedHandler>();

builder.Services.AddScoped<
    INewsletterEventDispatcher,
    NewsletterEventDispatcher>();

// ==========================================
// 4. EMAIL SETTINGS
// ==========================================

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

// ==========================================
// 5. MICROSOFT GRAPH SERVICES
// ==========================================

// Microsoft account OAuth token service
builder.Services.AddSingleton<OutlookTokenService>();

// Microsoft Graph email sender
builder.Services.AddHttpClient<GraphEmailSender>();

// Development email sender
builder.Services.AddScoped<DevelopmentEmailSender>();

// Existing email service
builder.Services.AddScoped<IEmailService, EmailService>();

// ==========================================
// 6. SELECT EMAIL SENDER
// ==========================================

var enableSending = builder.Configuration
    .GetValue<bool>("EmailSettings:EnableSending");

builder.Services.AddScoped<IEmailSender>(provider =>
{
    if (enableSending)
    {
        return provider.GetRequiredService<GraphEmailSender>();
    }

    return provider.GetRequiredService<DevelopmentEmailSender>();
});

// ==========================================
// 7. BACKGROUND DELIVERY WORKER
// ==========================================

builder.Services.AddHostedService<DeliveryWorker>();

// ==========================================
// 8. CORS CONFIGURATION
// ==========================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactClient", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5000",
                "http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// ==========================================
// 9. BUILD APPLICATION
// ==========================================

var app = builder.Build();

// ==========================================
// 10. SWAGGER
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI();
}

// ==========================================
// 11. MIDDLEWARE
// ==========================================

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("ReactClient");

// ==========================================
// 12. DEVELOPMENT MICROSOFT SIGN-IN
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.MapPost(
        "/api/auth/microsoft/signin",
        async (
            HttpContext context,
            OutlookTokenService tokenService,
            ILogger<Program> logger,
            CancellationToken ct) =>
        {
            // Only allow requests from localhost
            var remoteIp =
                context.Connection.RemoteIpAddress;

            if (remoteIp is null ||
                !IPAddress.IsLoopback(remoteIp))
            {
                return Results.StatusCode(
                    StatusCodes.Status403Forbidden);
            }

            try
            {
                // Authenticate personal Microsoft account
                string account =
                    await tokenService.SignInAsync(ct);

                logger.LogInformation(
                    "Microsoft account authentication successful.");

                return Results.Ok(new
                {
                    success = true,
                    message =
                        "Microsoft authentication successful.",
                    account
                });
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                logger.LogInformation(
                    "Microsoft authentication request canceled.");

                return Results.StatusCode(499);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Microsoft authentication failed.");

                return Results.Problem(
                    title: "Microsoft authentication failed",
                    detail:
                        "Check the server logs for details.",
                    statusCode: 500);
            }
        });
}

// ==========================================
// 13. DEVELOPMENT MICROSOFT GRAPH EMAIL TEST
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.MapPost(
        "/api/email/test",
        async (
            HttpContext context,
            IEmailSender emailSender,
            ILogger<Program> logger,
            CancellationToken ct) =>
        {
            // Only allow local requests
            var remoteIp = context.Connection.RemoteIpAddress;

            if (remoteIp is null ||
                !IPAddress.IsLoopback(remoteIp))
            {
                return Results.StatusCode(
                    StatusCodes.Status403Forbidden);
            }

            try
            {
                // Send a test email to the authenticated MSN account
                string recipient = "wooden5730@msn.com";

                string subject =
                    "Wooden Newsletter - Microsoft Graph Test";

                string html = """
                    <html>
                    <body>
                        <h2>Wooden Newsletter</h2>
                        <p>Microsoft Graph email test.</p>
                        <p>Your ASP.NET Core email integration is working
                        if this message arrives successfully.</p>
                    </body>
                    </html>
                    """;

                await emailSender.SendAsync(
                    recipient,
                    subject,
                    html,
                    ct);

                logger.LogInformation(
                    "Microsoft Graph test email submitted.");

                return Results.Ok(new
                {
                    success = true,
                    message = "Test email submitted to Microsoft Graph.",
                    recipient
                });
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                return Results.StatusCode(499);
            }
            catch (Exception ex)
{
    logger.LogError(
        ex,
        "Microsoft Graph test email failed.");

    return Results.Problem(
        title: "Test email failed",
        detail: "Check the server logs for details.",
        statusCode: StatusCodes.Status500InternalServerError);
}
        });
}

// ==========================================
// 13. CONTROLLERS
// ==========================================


app.MapControllers();

// ==========================================
// 14. START APPLICATION
// ==========================================

app.Run() ;
