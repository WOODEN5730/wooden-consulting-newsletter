
using System.Threading.Channels;

namespace WoodenNewsletter.Api.Events;

public sealed record DeliveryJob(
    int NewsletterId,
    int SubscriberId,
    string Email,
    string Subject);

public sealed class DeliveryQueue
{
    private readonly Channel<DeliveryJob> _channel =
        Channel.CreateBounded<DeliveryJob>(
            new BoundedChannelOptions(5000)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false
            });

    // Add a delivery job to the queue.
    public ValueTask EnqueueAsync(
        DeliveryJob job,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(job);

        return _channel.Writer.WriteAsync(job, ct);
    }

    // Read delivery jobs asynchronously.
    public IAsyncEnumerable<DeliveryJob> ReadAllAsync(
        CancellationToken ct)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }
}
