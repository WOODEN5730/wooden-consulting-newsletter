using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WoodenNewsletter.Api.Data;
using WoodenNewsletter.Api.Models;

namespace WoodenNewsletter.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DashboardController(NewsletterDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var result = new
        {
            totalSubscribers = await db.Subscribers.CountAsync(ct),
            activeSubscribers = await db.Subscribers.CountAsync(s => s.IsActive && s.HasConsented, ct),
            totalNewsletters = await db.Newsletters.CountAsync(ct),
            publishedNewsletters = await db.Newsletters.CountAsync(n => n.Status == NewsletterStatus.Published, ct),
            queuedDeliveries = await db.DeliveryRecords.CountAsync(d => d.Status == DeliveryStatus.Queued, ct),
            sentDeliveries = await db.DeliveryRecords.CountAsync(d => d.Status == DeliveryStatus.Sent, ct)
        };
        return Ok(result);
    }
}
