using System.Collections.Concurrent;
using MailKit.Net.Smtp;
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
    private readonly EmailSettings _settings = emailOptions.Value;

    // Tracks deliveries currently waiting in the queue.
    private readonly ConcurrentDictionary<
        (int NewsletterId, int SubscriberId),
        byte> _queuedDeliveries = new();

    // --------------------------------------------------
    // Worker startup
    // --------------------------------------------------

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        try
        {
            // Start consuming before recovering pending records.
            var consumerTask = ConsumeQueueAsync(stoppingToken);

            await RecoverQueuedDeliveriesAsync(stoppingToken);

            // Start the periodic retry scheduler.
            var schedulerTask =
                RunRetrySchedulerAsync(stoppingToken);

            await Task.WhenAll(
                consumerTask,
                schedulerTask);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation(
                "Delivery worker stopped.");
        }
        catch (Exception ex)
        {
            logger.LogCritical(
                ex,
                "Delivery worker stopped unexpectedly.");
        }
    }

    // --------------------------------------------------
    // Queue consumer
    // --------------------------------------------------

    private async Task ConsumeQueueAsync(
        CancellationToken ct)
    {
        await foreach (var job in queue.ReadAllAsync(ct))
        {
            try
            {
                await ProcessDeliveryAsync(job, ct);
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Unexpected delivery error for newsletter {NewsletterId}, subscriber {SubscriberId}.",
                    job.NewsletterId,
                    job.SubscriberId);

                await MarkAwaitingReviewAsync(
                    job,
                    ex.Message);
            }
            finally
            {
                _queuedDeliveries.TryRemove(
                    (job.NewsletterId, job.SubscriberId),
                    out _);
            }
        }
    }

    // --------------------------------------------------
    // Startup recovery
    // --------------------------------------------------

    private async Task RecoverQueuedDeliveriesAsync(
        CancellationToken ct)
    {
        await using var scope =
            scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<NewsletterDbContext>();

        // Interrupted deliveries require manual review.
        var interrupted = await db.DeliveryRecords
            .Where(d =>
                d.Status == DeliveryStatus.Processing)
            .ToListAsync(ct);

        foreach (var record in interrupted)
        {
            record.Status = DeliveryStatus.AwaitingReview;

            record.Error =
                "Application restarted while delivery was processing. Delivery outcome is unknown.";

            record.CompletedUtc = DateTime.UtcNow;
            record.NextRetryUtc = null;
        }

        if (interrupted.Count > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        // Recover queued deliveries and retries that are already due.
        var pending = await db.DeliveryRecords
            .AsNoTracking()
            .Where(d =>
                d.Status == DeliveryStatus.Queued ||
                (
                    d.Status == DeliveryStatus.Failed &&
                    d.NextRetryUtc != null &&
                    d.NextRetryUtc <= DateTime.UtcNow &&
                    d.RetryCount <= d.MaxRetries
                ))
            .OrderBy(d => d.Id)
            .Select(d => new
            {
                d.NewsletterId,
                d.SubscriberId,
                d.RecipientEmail
            })
            .ToListAsync(ct);

        foreach (var record in pending)
        {
            await EnqueueTrackedAsync(
                new DeliveryJob(
                    record.NewsletterId,
                    record.SubscriberId,
                    record.RecipientEmail,
                    string.Empty),
                ct);
        }

        logger.LogInformation(
            "Recovered {Count} pending deliveries. Marked {InterruptedCount} interrupted deliveries for review.",
            pending.Count,
            interrupted.Count);
    }

    // --------------------------------------------------
    // Tracked queue insertion
    // --------------------------------------------------

    private async Task<bool> EnqueueTrackedAsync(
        DeliveryJob job,
        CancellationToken ct)
    {
        var key = (
            job.NewsletterId,
            job.SubscriberId);

        if (!_queuedDeliveries.TryAdd(key, 0))
        {
            return false;
        }

        try
        {
            await queue.EnqueueAsync(job, ct);

            return true;
        }
        catch
        {
            _queuedDeliveries.TryRemove(
                key,
                out _);

            throw;
        }
    }

    // --------------------------------------------------
    // Periodic retry scheduler
    // --------------------------------------------------

    private async Task RunRetrySchedulerAsync(
        CancellationToken ct)
    {
        var pollingInterval =
            TimeSpan.FromSeconds(15);

        logger.LogInformation(
            "Delivery retry scheduler started. Polling interval: {Interval}.",
            pollingInterval);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ScheduleDueRetriesAsync(ct);
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Error scheduling delivery retries.");
            }

            await Task.Delay(
                pollingInterval,
                ct);
        }

        logger.LogInformation(
            "Delivery retry scheduler stopped.");
    }

    // --------------------------------------------------
    // Find and enqueue due retries
    // --------------------------------------------------

    private async Task ScheduleDueRetriesAsync(
        CancellationToken ct)
    {
        await using var scope =
            scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<NewsletterDbContext>();

        var now = DateTime.UtcNow;

        var dueRetries = await db.DeliveryRecords
            .AsNoTracking()
            .Where(d =>
                d.Status == DeliveryStatus.Failed &&
                d.NextRetryUtc != null &&
                d.NextRetryUtc <= now &&
                d.RetryCount <= d.MaxRetries)
            .OrderBy(d => d.NextRetryUtc)
            .ThenBy(d => d.Id)
            .Select(d => new
            {
                d.NewsletterId,
                d.SubscriberId,
                d.RecipientEmail
            })
            .ToListAsync(ct);

        var scheduledCount = 0;

        foreach (var record in dueRetries)
        {
            var job = new DeliveryJob(
                record.NewsletterId,
                record.SubscriberId,
                record.RecipientEmail,
                string.Empty);

            if (await EnqueueTrackedAsync(job, ct))
            {
                scheduledCount++;
            }
        }

        if (scheduledCount > 0)
        {
            logger.LogInformation(
                "Scheduled {Count} due delivery retries.",
                scheduledCount);
        }
    }

    // --------------------------------------------------
    // Process individual delivery
    // --------------------------------------------------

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

        while (!ct.IsCancellationRequested)
        {
            var record = await db.DeliveryRecords
                .FirstOrDefaultAsync(
                    d =>
                        d.NewsletterId == job.NewsletterId &&
                        d.SubscriberId == job.SubscriberId,
                    ct);

            if (record is null)
            {
                logger.LogWarning(
                    "Delivery record not found for newsletter {NewsletterId}, subscriber {SubscriberId}.",
                    job.NewsletterId,
                    job.SubscriberId);

                return;
            }

            bool isQueued =
                record.Status == DeliveryStatus.Queued;

            bool isScheduledRetry =
                record.Status == DeliveryStatus.Failed &&
                record.NextRetryUtc.HasValue &&
                record.RetryCount <= record.MaxRetries &&
                record.NextRetryUtc <= DateTime.UtcNow;

            if (!isQueued && !isScheduledRetry)
            {
                return;
            }

            var newsletter = await db.Newsletters.FindAsync(
                new object[] { job.NewsletterId },
                ct);

            var subscriber = await db.Subscribers.FindAsync(
                new object[] { job.SubscriberId },
                ct);

            if (newsletter is null || subscriber is null)
            {
                MarkSkipped(
                    record,
                    "Newsletter or subscriber not found.");

                await db.SaveChangesAsync(ct);

                return;
            }

            // Recheck subscriber eligibility.
            var eligible =
                subscriber.IsActive &&
                subscriber.HasConsented &&
                subscriber.ConsentedUtc != null &&
                subscriber.UnsubscribedUtc == null &&
                string.Equals(
                    subscriber.Email,
                    record.RecipientEmail,
                    StringComparison.OrdinalIgnoreCase);

            if (!eligible)
            {
                MarkSkipped(
                    record,
                    "Subscriber is no longer eligible for delivery.");

                await db.SaveChangesAsync(ct);

                return;
            }

            // Mark as processing before contacting SMTP.
            record.Status = DeliveryStatus.Processing;
            record.LastAttemptUtc = DateTime.UtcNow;
            record.NextRetryUtc = null;
            record.CompletedUtc = null;
            record.Error = null;

            await db.SaveChangesAsync(ct);

            try
            {
                await sender.SendAsync(
                    record.RecipientEmail,
                    newsletter.Subject,
                    newsletter.HtmlContent,
                    ct);

                record.Status = _settings.EnableSending
                    ? DeliveryStatus.Sent
                    : DeliveryStatus.Skipped;

                record.Error = _settings.EnableSending
                    ? null
                    : "Development mode: email simulated.";

                record.CompletedUtc = DateTime.UtcNow;
                record.NextRetryUtc = null;

                await db.SaveChangesAsync(ct);

                logger.LogInformation(
                    "Delivery completed with status {Status} for newsletter {NewsletterId}, subscriber {SubscriberId}.",
                    record.Status,
                    job.NewsletterId,
                    job.SubscriberId);

                return;
            }
            catch (SmtpCommandException ex)
            {
                int smtpCode = (int)ex.StatusCode;

                if (smtpCode >= 400 && smtpCode < 500)
                {
                    // A temporary SMTP response does not by itself
                    // establish that message acceptance did not occur.
                    // Automatic retry requires confirmation that the
                    // failed command was safely retryable.

                    record.RetryCount++;
                    record.Error = LimitError(ex.Message);

                    if (record.RetryCount <= record.MaxRetries)
                    {
                        var delay =
                            GetRetryDelay(record.RetryCount);

                        record.Status = DeliveryStatus.Failed;
                        record.NextRetryUtc =
                            DateTime.UtcNow.Add(delay);

                        record.CompletedUtc = null;

                        await db.SaveChangesAsync(ct);

                        logger.LogWarning(
                            "Temporary SMTP response. Retry {RetryCount} of {MaxRetries} scheduled in {Delay}.",
                            record.RetryCount,
                            record.MaxRetries,
                            delay);

                        return;
                    }
                }

                record.Status = DeliveryStatus.Failed;
                record.NextRetryUtc = null;
                record.CompletedUtc = DateTime.UtcNow;
                record.Error = LimitError(ex.Message);

                await db.SaveChangesAsync(ct);

                logger.LogError(
                    "SMTP delivery failed. SMTP status code: {StatusCode}.",
                    smtpCode);

                return;
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                // Leave Processing for startup recovery.
                throw;
            }
            catch (Exception ex)
            {
                // SMTP outcome may be uncertain.
                // Do not automatically resend.
                record.Status =
                    DeliveryStatus.AwaitingReview;

                record.Error = LimitError(
                    $"SMTP outcome is unknown. Manual review required. {ex.Message}");

                record.NextRetryUtc = null;
                record.CompletedUtc = DateTime.UtcNow;

                await db.SaveChangesAsync(ct);

                logger.LogError(
                    ex,
                    "Delivery outcome is unknown. Automatic retry prevented.");

                return;
            }
        }
    }

    // --------------------------------------------------
    // Mark delivery for manual review
    // --------------------------------------------------

    private async Task MarkAwaitingReviewAsync(
        DeliveryJob job,
        string error)
    {
        try
        {
            await using var scope =
                scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<NewsletterDbContext>();

            var record = await db.DeliveryRecords
                .FirstOrDefaultAsync(
                    d =>
                        d.NewsletterId == job.NewsletterId &&
                        d.SubscriberId == job.SubscriberId);

            if (record is null ||
                record.Status != DeliveryStatus.Processing)
            {
                return;
            }

            record.Status =
                DeliveryStatus.AwaitingReview;

            record.Error = LimitError(error);
            record.NextRetryUtc = null;
            record.CompletedUtc = DateTime.UtcNow;

            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Could not update delivery review status.");
        }
    }

    // --------------------------------------------------
    // Mark delivery skipped
    // --------------------------------------------------

    private static void MarkSkipped(
        DeliveryRecord record,
        string reason)
    {
        record.Status = DeliveryStatus.Skipped;
        record.Error = reason;
        record.NextRetryUtc = null;
        record.CompletedUtc = DateTime.UtcNow;
    }

    // --------------------------------------------------
    // Exponential retry delay
    // --------------------------------------------------

    private static TimeSpan GetRetryDelay(
        int retryCount)
    {
        var seconds = Math.Min(
            15 * Math.Pow(2, retryCount - 1),
            300);

        return TimeSpan.FromSeconds(seconds);
    }

    // --------------------------------------------------
    // Limit stored error message length
    // --------------------------------------------------

    private static string LimitError(
        string message)
    {
        const int maxLength = 2000;

        return message.Length <= maxLength
            ? message
            : message[..maxLength];
    }
}
