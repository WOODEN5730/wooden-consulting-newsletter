using Microsoft.EntityFrameworkCore;
using WoodenNewsletter.Api.Data;

namespace WoodenNewsletter.Api.Events;

// This handler responds to the C# NewsletterPublished event by creating queued delivery records.
public sealed class NewsletterPublishedHandler(
    NewsletterDbContext db,
    DeliveryQueue queue,
    ILogger<NewsletterPublishedHandler> logger)
{
    public async Task HandleAsync(NewsletterPublishedEventArgs args, CancellationToken ct)
    {
        var recipients = await db.Subscribers
            .Where(s => s.IsActive && s.HasConsented)
            .Select(s => new { s.Id, s.Email })
            .ToListAsync(ct);

        var newRecipients = new List<(int Id, string Email)>();
        foreach (var recipient in recipients)
        {
            var alreadyQueued = await db.DeliveryRecords.AnyAsync(
                d => d.NewsletterId == args.NewsletterId && d.SubscriberId == recipient.Id, ct);
            if (alreadyQueued) continue;

            db.DeliveryRecords.Add(new Models.DeliveryRecord
            {
                NewsletterId = args.NewsletterId,
                SubscriberId = recipient.Id,
                RecipientEmail = recipient.Email,
                Status = Models.DeliveryStatus.Queued
            });
            newRecipients.Add((recipient.Id, recipient.Email));
        }

        // Persist queue records before publishing jobs to the worker. This prevents
        // the worker from reading a job before its corresponding database row exists.
        await db.SaveChangesAsync(ct);

        foreach (var recipient in newRecipients)
        {
            await queue.EnqueueAsync(
                new DeliveryJob(args.NewsletterId, recipient.Id, recipient.Email, args.Subject), ct);
        }

        logger.LogInformation("Queued {Count} eligible recipients for newsletter {NewsletterId}",
            newRecipients.Count, args.NewsletterId);
    }
}
