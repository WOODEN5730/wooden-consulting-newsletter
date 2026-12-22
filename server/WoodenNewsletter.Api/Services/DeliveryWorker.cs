using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WoodenNewsletter.Api.Data;
using WoodenNewsletter.Api.Events;
using WoodenNewsletter.Api.Models;

namespace WoodenNewsletter.Api.Services;

public sealed class DeliveryWorker(
    IServiceScopeFactory scopeFactory,
    DeliveryQueue queue,
    ILogger<DeliveryWorker> logger,
    IOptions<EmailSettings> emailOptions
) : BackgroundService
{
    private readonly EmailSettings _emailSettings = emailOptions.Value;

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await foreach (
            var job in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessDeliveryAsync(
                    job,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Delivery failed for newsletter {NewsletterId}, subscriber {SubscriberId}",
                    job.NewsletterId,
                    job.SubscriberId);

                try
                {
                    await MarkFailedAsync(
                        job,
                        ex.Message,
                        CancellationToken.None);
                }
                catch (Exception saveEx)
                {
                    logger.LogError(
                        saveEx,
                        "Failed to persist delivery failure.");
                }
            }
        }
    }

    private async Task ProcessDeliveryAsync(
        DeliveryJob job,
        CancellationToken ct)
    {
        await using var scope =
            scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<NewsletterDbContext>();

        var sender = scope.ServiceProvider
            .GetRequiredService<IEmailSender>();

        // STEP 1: Retrieve delivery record
        var record = await db.DeliveryRecords
            .FirstOrDefaultAsync(
                d => d.NewsletterId == job.NewsletterId &&
                     d.SubscriberId == job.SubscriberId,
                ct);

        if (record is null)
        {
            logger.LogWarning(
                "Delivery record missing for newsletter {NewsletterId}, subscriber {SubscriberId}",
                job.NewsletterId,
                job.SubscriberId);

            return;
        }

        // STEP 2: Process queued deliveries only
        if (record.Status != DeliveryStatus.Queued)
        {
            logger.LogInformation(
                "Delivery {DeliveryId} ignored. Status: {Status}",
                record.Id,
                record.Status);

            return;
        }

        // STEP 3: Retrieve newsletter
        var newsletter = await db.Newsletters.FindAsync(
            new object[] { job.NewsletterId },
            ct);

        // STEP 4: Retrieve subscriber
        var subscriber = await db.Subscribers.FindAsync(
            new object[] { job.SubscriberId },
            ct);

        if (newsletter is null || subscriber is null)
        {
            record.Status = DeliveryStatus.Skipped;
            record.Error = "Newsletter or subscriber missing.";
            record.CompletedUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);

            return;
        }

        // STEP 5: Validate subscriber eligibility
        string? eligibilityError = null;

        if (!subscriber.IsActive)
        {
            eligibilityError = "Subscriber is inactive.";
        }
        else if (!subscriber.HasConsented)
        {
            eligibilityError = "Subscriber has not consented.";
        }
        else if (subscriber.ConsentedUtc is null)
        {
            eligibilityError = "Subscriber consent date is missing.";
        }
        else if (subscriber.UnsubscribedUtc is not null)
        {
            eligibilityError = "Subscriber has unsubscribed.";
        }
        else if (!string.Equals(
            subscriber.Email,
            record.RecipientEmail,
            StringComparison.OrdinalIgnoreCase))
        {
            eligibilityError =
                "Recipient email does not match subscriber.";
        }

        if (eligibilityError is not null)
        {
            record.Status = DeliveryStatus.Skipped;
            record.Error = eligibilityError;
            record.CompletedUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);

            logger.LogWarning(
                "Delivery {DeliveryId} skipped: {Reason}",
                record.Id,
                eligibilityError);

            return;
        }

        // STEP 6: Mark delivery as processing
        record.Status = DeliveryStatus.Processing;
        record.Error = null;
        record.CompletedUtc = null;

        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Processing delivery {DeliveryId}",
            record.Id);

        // STEP 7: Send newsletter
        await sender.SendAsync(
            record.RecipientEmail,
            newsletter.Subject,
            newsletter.HtmlContent,
            ct);

  // STEP 8: Update delivery status
    if (_emailSettings.EnableSending)
    {
        record.Status = DeliveryStatus.Sent;
        record.Error = null;
    }
    else
    {
        record.Status = DeliveryStatus.Skipped;
        record.Error = "Development mode: email simulated.";
    }

    record.CompletedUtc = DateTime.UtcNow;

    await db.SaveChangesAsync(ct);

    logger.LogInformation(
        "Delivery {DeliveryId} completed with status {Status}",
        record.Id,
        record.Status);   
    }

   private async Task MarkFailedAsync(
    DeliveryJob job,
    string error,
    CancellationToken ct)
{
    await using var scope =
        scopeFactory.CreateAsyncScope();

    var db = scope.ServiceProvider
        .GetRequiredService<NewsletterDbContext>();

    var record = await db.DeliveryRecords
        .FirstOrDefaultAsync(
            d => d.NewsletterId == job.NewsletterId &&
                 d.SubscriberId == job.SubscriberId,
            ct);

    if (record is null)
        return;

    // Only update unfinished deliveries
    if (record.Status != DeliveryStatus.Processing &&
        record.Status != DeliveryStatus.Queued)
    {
        return;
    }

    record.Status = DeliveryStatus.Failed;
    record.Error = error;
    record.CompletedUtc = DateTime.UtcNow;

    await db.SaveChangesAsync(ct);

    logger.LogError(
        "Delivery {DeliveryId} marked as failed: {Error}",
        record.Id,
        error);
    }
}