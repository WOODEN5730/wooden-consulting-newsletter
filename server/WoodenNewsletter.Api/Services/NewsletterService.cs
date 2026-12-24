
using Microsoft.EntityFrameworkCore;
using WoodenNewsletter.Api.Contracts;
using WoodenNewsletter.Api.Data;
using WoodenNewsletter.Api.Events;
using WoodenNewsletter.Api.Models;

namespace WoodenNewsletter.Api.Services;

public sealed class NewsletterService(
    NewsletterDbContext db,
    INewsletterEventDispatcher events)
{
    public Task<List<Newsletter>> GetAllAsync(
        CancellationToken ct) =>
        db.Newsletters
            .OrderByDescending(n => n.CreatedUtc)
            .ToListAsync(ct);

    public Task<Newsletter?> GetByIdAsync(
        int id,
        CancellationToken ct)
    {
        return db.Newsletters
            .FirstOrDefaultAsync(n => n.Id == id, ct);
    }

    public async Task<Newsletter> CreateAsync(
        SaveNewsletterRequest request,
        CancellationToken ct)
    {
        var item = new Newsletter
        {
            Title = request.Title.Trim(),
            Subject = request.Subject.Trim(),
            HtmlContent = request.HtmlContent
        };

        db.Newsletters.Add(item);
        await db.SaveChangesAsync(ct);

        return item;
    }

    public async Task<Newsletter?> UpdateAsync(
        int id,
        SaveNewsletterRequest request,
        CancellationToken ct)
    {
        var item = await db.Newsletters.FindAsync([id], ct);

        if (item is null || item.Status != NewsletterStatus.Draft)
            return null;

        item.Title = request.Title.Trim();
        item.Subject = request.Subject.Trim();
        item.HtmlContent = request.HtmlContent;

        await db.SaveChangesAsync(ct);

        return item;
    }

    public async Task<Newsletter?> PublishAsync(
        int id,
        CancellationToken ct)
    {
        var item = await db.Newsletters.FindAsync([id], ct);

        if (item is null)
            return null;

        if (item.Status != NewsletterStatus.Draft)
            throw new InvalidOperationException(
                "Only draft newsletters can be published.");

        item.Status = NewsletterStatus.Published;
        item.PublishedUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        await events.DispatchPublishedAsync(
            new NewsletterPublishedEventArgs(
                item.Id,
                item.Title,
                item.Subject),
            ct);

        return item;
    }
}
