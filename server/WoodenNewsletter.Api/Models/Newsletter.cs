namespace WoodenNewsletter.Api.Models;

public enum NewsletterStatus { Draft, Published, Archived }

public sealed class Newsletter
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Subject { get; set; }
    public required string HtmlContent { get; set; }
    public NewsletterStatus Status { get; set; } = NewsletterStatus.Draft;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedUtc { get; set; }
}
