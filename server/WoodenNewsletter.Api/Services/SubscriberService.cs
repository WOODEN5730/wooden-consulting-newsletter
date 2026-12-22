using Microsoft.EntityFrameworkCore;
using WoodenNewsletter.Api.Contracts;
using WoodenNewsletter.Api.Data;
using WoodenNewsletter.Api.Models;

namespace WoodenNewsletter.Api.Services;

public sealed class SubscriberService(NewsletterDbContext db)
{
    // Retrieve all subscribers
    public Task<List<Subscriber>> GetAllAsync(
        CancellationToken ct) =>
        db.Subscribers
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ToListAsync(ct);

    // Create a new subscriber
    public async Task<Subscriber> CreateAsync(
        CreateSubscriberRequest request,
        CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Subscribers.AnyAsync(
            s => s.Email == email, ct))
        {
            throw new InvalidOperationException(
                "A subscriber with this email already exists.");
        }

        var now = DateTime.UtcNow;

        var subscriber = new Subscriber
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,

            HasConsented = request.HasConsented,

            IsActive = request.HasConsented,

            CreatedUtc = now,

            ConsentedUtc = request.HasConsented
                ? now
                : null,

            UnsubscribedUtc = null
        };

        db.Subscribers.Add(subscriber);

        await db.SaveChangesAsync(ct);

        return subscriber;
    }

    // Activate or deactivate a subscriber
    public async Task<Subscriber?> SetStatusAsync(
        int id,
        bool active,
        CancellationToken ct)
    {
        var subscriber = await db.Subscribers
            .FindAsync([id], ct);

        if (subscriber is null)
            return null;

        // Deactivate subscriber
        if (!active)
        {
            subscriber.IsActive = false;
            subscriber.HasConsented = false;
            subscriber.UnsubscribedUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);

            return subscriber;
        }

        // Prevent activation without valid consent
        if (!subscriber.HasConsented ||
            subscriber.ConsentedUtc is null ||
            subscriber.UnsubscribedUtc is not null)
        {
            throw new InvalidOperationException(
                "Subscriber requires verified consent before activation.");
        }

        subscriber.IsActive = true;

        await db.SaveChangesAsync(ct);

        return subscriber;
    }
    public async Task<bool> IsEligibleAsync(
    int subscriberId,
    CancellationToken ct)
{
    return await db.Subscribers.AnyAsync(
        s =>
            s.Id == subscriberId &&
            s.IsActive &&
            s.HasConsented &&
            s.ConsentedUtc != null &&
            s.UnsubscribedUtc == null,
        ct);
}
}