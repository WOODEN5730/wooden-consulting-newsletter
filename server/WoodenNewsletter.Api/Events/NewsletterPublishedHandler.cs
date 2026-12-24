
using Microsoft.EntityFrameworkCore;
using WoodenNewsletter.Api.Data;
using WoodenNewsletter.Api.Models;

namespace WoodenNewsletter.Api.Events;

public sealed class NewsletterPublishedHandler(
    NewsletterDbContext db,
    DeliveryQueue queue,
    ILogger<NewsletterPublishedHandler> logger)
{
    public async Task HandleAsync(
        NewsletterPublishedEventArgs args,
        CancellationToken ct)
    {
        // 1. Retrieve eligible subscribers.
        var recipients = await db.Subscribers
            .AsNoTracking()
            .Where(s =>
                s.IsActive &&
                s.HasConsented &&
                s.ConsentedUtc != null &&
                s.UnsubscribedUtc == null)
            .Select(s => new
            {
                s.Id,
                s.Email
            })
            .ToListAsync(ct);

        if (recipients.Count == 0)
        {
            logger.LogInformation(
                "No eligible recipients for newsletter {NewsletterId}.",
                args.NewsletterId);

            return;
        }

        // 2. Retrieve existing delivery records in one query.
        var recipientIds = recipients
            .Select(r => r.Id)
            .ToList();

        var existingSubscriberIds = await db.DeliveryRecords
            .Where(d =>
                d.NewsletterId == args.NewsletterId &&
                recipientIds.Contains(d.SubscriberId))
            .Select(d => d.SubscriberId)
            .ToListAsync(ct);

        var existingIds = existingSubscriberIds.ToHashSet();

        // 3. Identify recipients without existing delivery records.
        var newRecipients = recipients
            .Where(r => !existingIds.Contains(r.Id))
            .ToList();

        if (newRecipients.Count == 0)
        {
            logger.LogInformation(
                "No new delivery records required for newsletter {NewsletterId}.",
                args.NewsletterId);

            return;
        }

        // 4. Create queued delivery records.
        foreach (var recipient in newRecipients)
        {
            db.DeliveryRecords.Add(new DeliveryRecord
            {
                NewsletterId = args.NewsletterId,
                SubscriberId = recipient.Id,
                RecipientEmail = recipient.Email,
                Status = DeliveryStatus.Queued
            });
        }

        // 5. Persist records before enqueueing jobs.
        await db.SaveChangesAsync(ct);

        // 6. Add jobs to the background delivery queue.
        foreach (var recipient in newRecipients)
        {
            await queue.EnqueueAsync(
                new DeliveryJob(
                    args.NewsletterId,
                    recipient.Id,
                    recipient.Email,
                    args.Subject),
                ct);
        }

        logger.LogInformation(
            "Queued {Count} eligible recipients for newsletter {NewsletterId}.",
            newRecipients.Count,
            args.NewsletterId);
    }
}
