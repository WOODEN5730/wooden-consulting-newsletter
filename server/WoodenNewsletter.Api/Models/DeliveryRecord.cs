
namespace WoodenNewsletter.Api.Models;

public enum DeliveryStatus
{
    Queued = 0,
    Processing = 1,
    Sent = 2,
    Failed = 3,
    Skipped = 4,
    AwaitingReview = 5
}

public sealed class DeliveryRecord
{
    public int Id { get; set; }

    public int NewsletterId { get; set; }

    public int SubscriberId { get; set; }

    public required string RecipientEmail { get; set; }

    public DeliveryStatus Status { get; set; }
        = DeliveryStatus.Queued;

    public DateTime CreatedUtc { get; set; }
        = DateTime.UtcNow;

    public DateTime? CompletedUtc { get; set; }

    public string? Error { get; set; }

    // Number of delivery retries performed
    public int RetryCount { get; set; } = 0;

    // Maximum permitted retries
    public int MaxRetries { get; set; } = 3;

    // Next scheduled retry time
    public DateTime? NextRetryUtc { get; set; }

    // Most recent delivery attempt time
    public DateTime? LastAttemptUtc { get; set; }
}
