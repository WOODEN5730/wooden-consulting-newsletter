namespace WoodenNewsletter.Api.Models;

public sealed class Subscriber
{
    public int Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public bool IsActive { get; set; } = false;
    public bool HasConsented { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
     // Date subscriber provided newsletter consent
    public DateTime? ConsentedUtc { get; set; }
    public DateTime? UnsubscribedUtc { get; set; }
}
