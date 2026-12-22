namespace WoodenNewsletter.Api.Models;

public enum DeliveryStatus
{
    Queued = 0,
    Processing = 1,
    Sent = 2,
    Failed = 3,
    Skipped = 4
}

public sealed class DeliveryRecord
{
    public int Id { get; set; }
    public int NewsletterId { get; set; }
    public int SubscriberId { get; set; }
    public required string RecipientEmail { get; set; }
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Queued;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedUtc { get; set; }
    public string? Error { get; set; }
}
